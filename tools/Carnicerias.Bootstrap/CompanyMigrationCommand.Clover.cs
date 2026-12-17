using System.Text.Json;
using System.Text.Json.Nodes;
using Carnicerias.PlatformAccess;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
namespace Carnicerias.Bootstrap;
internal static partial class CompanyMigrationCommand
{
 private static async Task MoveCloverAsync(string identityFile,string sourceKeys,string targetKeys)
 {
  if(!OperatingSystem.IsLinux()||sourceKeys!="/source-keys")throw new InvalidOperationException("CLOVER_MOVE_PLATFORM_MISMATCH");
  var m=JsonNode.Parse(await File.ReadAllTextAsync(identityFile))!;var tenant=Guid.Parse(m["tenantId"]!.GetValue<string>());var company=Guid.Parse(m["companyId"]!.GetValue<string>());var torito=Guid.Parse(m["toritoCompanyId"]!.GetValue<string>());var sourceTenant=Guid.Parse(m["toritoTenantId"]!.GetValue<string>());
  if(m["code"]!.GetValue<string>()!="RUSTICA"||targetKeys!="/tenant-keys/"+tenant.ToString("N"))throw new InvalidOperationException("CLOVER_MOVE_TARGET_MISMATCH");
  var src=new NpgsqlConnectionStringBuilder(await File.ReadAllTextAsync(Environment.GetEnvironmentVariable("CARNICERIAS_MIGRATION_SOURCE_FILE")!));
  var dst=new NpgsqlConnectionStringBuilder(await File.ReadAllTextAsync(Environment.GetEnvironmentVariable("CARNICERIAS_MIGRATION_CONNECTION_FILE")!));
  if(src.Host!="db"||src.Database!="carnicerias_saas_dev"||src.Username!="carnicerias_saas_owner"||dst.Host!="db"||dst.Database!=SaasTenantResourceNames.For(tenant).Database||dst.Username!="postgres")throw new InvalidOperationException("CLOVER_MOVE_RESOURCE_MISMATCH");
  await using var source=new NpgsqlConnection(src.ConnectionString);await source.OpenAsync();
  var gateways=await Read(source,null,"SELECT COALESCE(jsonb_agg(to_jsonb(x)),'[]'::jsonb)::text FROM payments_cash.clover_gateway_settings x WHERE \"CompanyId\"=@company",torito);
  var bindings=await Read(source,null,"SELECT COALESCE(jsonb_agg(to_jsonb(x)),'[]'::jsonb)::text FROM payments_cash.clover_register_settings x WHERE \"CompanyId\"=@company",torito);
  if(gateways.Count!=1||bindings.Count!=1||gateways[0]!["RefreshAttemptId"] is not null)throw new InvalidOperationException("CLOVER_SOURCE_NOT_RECOVERABLE");
  var originalBinding=bindings[0]!.DeepClone();
  await File.WriteAllTextAsync(Path.Combine(Path.GetDirectoryName(identityFile)!,"source-clover-binding.json"),originalBinding.ToJsonString());
  var sourceTerminal=bindings[0]!["PosTerminalId"]!.GetValue<string>();var sourceDevice=bindings[0]!["DeviceId"]!.GetValue<string>();
  await using(var active=new NpgsqlCommand("SELECT count(*) FROM payments_cash.clover_payment_intents WHERE \"CompanyId\"=@company AND \"ConfirmedSaleId\" IS NULL AND \"Status\"<>3",source)){active.Parameters.AddWithValue("company",torito);if((long)(await active.ExecuteScalarAsync())! !=0)throw new InvalidOperationException("CLOVER_SOURCE_HAS_ACTIVE_PAYMENT");}
  var tables=new JsonObject{["payments_cash.clover_gateway_settings"]=gateways};
  using var old=Protection(sourceKeys,"Carnicerias.Cloud."+sourceTenant,true);using var current=Protection(targetKeys,"Carnicerias.Cloud."+tenant,false);
  TransformSecrets(tables,old.GetRequiredService<IDataProtectionProvider>(),true);TransformSecrets(tables,current.GetRequiredService<IDataProtectionProvider>(),false);
  await using var destination=new NpgsqlConnection(dst.ConnectionString);await destination.OpenAsync();await using var tx=await destination.BeginTransactionAsync();
  var terminal=await Read(destination,tx,"SELECT jsonb_agg(to_jsonb(x))::text FROM platform_access.pos_terminals x WHERE x.\"CompanyId\"=@company AND x.\"Id\"='47b6dae9-1a91-4ab6-9c53-dc4a80baf482'",company);if(terminal.Count!=1)throw new InvalidOperationException("RUSTICA_CAJA_A_NOT_FOUND");
  var admins=await Read(destination,tx,"SELECT jsonb_agg(to_jsonb(x))::text FROM platform_access.users x WHERE x.\"CompanyId\"=@company AND x.\"Username\"='saas-admin' AND x.\"IsActive\"",company);if(admins.Count!=1)throw new InvalidOperationException("RUSTICA_ADMIN_NOT_FOUND");
  var previous=await Read(destination,tx,"SELECT COALESCE(jsonb_agg(to_jsonb(x)),'[]'::jsonb)::text FROM payments_cash.clover_gateway_settings x");if(previous.Count!=0)throw new InvalidOperationException("CLOVER_TARGET_ALREADY_CONFIGURED");
  var gateway=gateways[0]!.AsObject();gateway["CompanyId"]=company;gateway["UpdatedByUserId"]=admins[0]!["Id"]!.DeepClone();gateway["UpdatedAtUtc"]=DateTimeOffset.UtcNow;
  var binding=bindings[0]!.AsObject();binding["CompanyId"]=company;binding["BranchId"]=terminal[0]!["BranchId"]!.DeepClone();binding["PosTerminalId"]=terminal[0]!["Id"]!.DeepClone();binding["UpdatedByUserId"]=admins[0]!["Id"]!.DeepClone();binding["UpdatedAtUtc"]=DateTimeOffset.UtcNow;
  // Unlink and verify the integration-disabled source BEFORE inserting the destination.
  await using(var release=new NpgsqlCommand("DELETE FROM payments_cash.clover_register_settings WHERE \"CompanyId\"=@company AND \"PosTerminalId\"=@terminal AND \"DeviceId\"=@device",source)){release.Parameters.AddWithValue("company",torito);release.Parameters.AddWithValue("terminal",Guid.Parse(sourceTerminal));release.Parameters.AddWithValue("device",sourceDevice);if(await release.ExecuteNonQueryAsync()!=1)throw new InvalidOperationException("CLOVER_SOURCE_UNLINK_NOT_CONFIRMED");}
  var afterUnlink=await Read(source,null,"SELECT COALESCE(jsonb_agg(to_jsonb(x)),'[]'::jsonb)::text FROM payments_cash.clover_register_settings x WHERE \"CompanyId\"=@company",torito);if(afterUnlink.Count!=0)throw new InvalidOperationException("CLOVER_SOURCE_STILL_ASSIGNED");
  try
  {
   foreach(var item in new[]{("payments_cash.clover_gateway_settings",gateway),("payments_cash.clover_register_settings",binding)}){await using var cmd=new NpgsqlCommand("INSERT INTO "+Table(item.Item1)+" SELECT (jsonb_populate_record(NULL::"+Table(item.Item1)+",@row::jsonb)).*",destination,tx);cmd.Parameters.AddWithValue("row",item.Item2.ToJsonString());await cmd.ExecuteNonQueryAsync();}
   await Exec(destination,tx,ValidateForeignKeysSql);await tx.CommitAsync();
  }
  catch
  {
   // Never restore the source unless rollback AND destination absence are independently confirmed.
   try{await tx.RollbackAsync();}catch{throw new InvalidOperationException("CLOVER_DESTINATION_UNCERTAIN_SOURCE_REMAINS_UNLINKED");}
   await using var verification=new NpgsqlConnection(dst.ConnectionString);await verification.OpenAsync();
   var absent=await Read(verification,null,"SELECT COALESCE(jsonb_agg(to_jsonb(x)),'[]'::jsonb)::text FROM payments_cash.clover_register_settings x WHERE \"CompanyId\"=@company",company);
   if(absent.Count!=0)throw new InvalidOperationException("CLOVER_DESTINATION_NOT_ABSENT_SOURCE_REMAINS_UNLINKED");
   await using(var compensate=new NpgsqlCommand("INSERT INTO payments_cash.clover_register_settings SELECT (jsonb_populate_record(NULL::payments_cash.clover_register_settings,@row::jsonb)).*",source)){compensate.Parameters.AddWithValue("row",originalBinding.ToJsonString());await compensate.ExecuteNonQueryAsync();}
   await using(var confirm=new NpgsqlCommand("SELECT to_jsonb(x)=@row::jsonb FROM payments_cash.clover_register_settings x WHERE \"CompanyId\"=@company AND \"PosTerminalId\"=@terminal",source)){confirm.Parameters.AddWithValue("row",originalBinding.ToJsonString());confirm.Parameters.AddWithValue("company",torito);confirm.Parameters.AddWithValue("terminal",Guid.Parse(sourceTerminal));if(!Equals(await confirm.ExecuteScalarAsync(),true))throw new InvalidOperationException("CLOVER_COMPENSATION_NOT_VERIFIED");}
   throw;
  }
  Console.WriteLine(JsonSerializer.Serialize(new{cloverMoved=true,code="RUSTICA",terminal="Caja A",paymentsSent=0}));
 }
}
