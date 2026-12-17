using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Carnicerias.PlatformAccess;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
namespace Carnicerias.Bootstrap;
internal static partial class CompanyMigrationCommand
{
 private static void Remap(JsonNode? node,Guid company)
 {
  if(node is JsonObject obj)foreach(var pair in obj.ToArray()){
   if(pair.Value is JsonValue v&&v.TryGetValue<string>(out var text)&&Guid.TryParse(text,out var id)&&id==Rustica)obj[pair.Key]=company;
   else Remap(pair.Value,company);
  }
  else if(node is JsonArray rows)foreach(var row in rows)Remap(row,company);
 }
 private static async Task ImportAsync(string privateKey,string input,string target,string keys,string evidence)
 {
  if(!OperatingSystem.IsLinux())throw new InvalidOperationException("TARGET_LINUX_REQUIRED");
  var identity=JsonNode.Parse(await File.ReadAllTextAsync(target))!;var tenant=Guid.Parse(identity["tenantId"]!.GetValue<string>());var company=Guid.Parse(identity["companyId"]!.GetValue<string>());
  if(identity["code"]!.GetValue<string>()!="RUSTICA"||company==Rustica)throw new InvalidOperationException("TARGET_IDENTITY_MISMATCH");
  var names=SaasTenantResourceNames.For(tenant);var parsed=new NpgsqlConnectionStringBuilder(await File.ReadAllTextAsync(Environment.GetEnvironmentVariable("CARNICERIAS_MIGRATION_CONNECTION_FILE")!));
  if(parsed.Host!="db"||parsed.Database!=names.Database||parsed.Username!="postgres"||Path.GetFullPath(keys)!="/tenant-keys/"+tenant.ToString("N"))throw new InvalidOperationException("TARGET_RESOURCE_MISMATCH");
  using var rsa=RSA.Create();rsa.ImportFromPem(await File.ReadAllTextAsync(privateKey));var file=await File.ReadAllBytesAsync(input);var hash=Convert.ToHexString(SHA256.HashData(file)).ToLowerInvariant();
  var plain=CloudIntegrationEnvelope.Open(JsonSerializer.Deserialize<CloudEncryptedTransfer>(file)!,rsa);
  try
  {
   var bundle=JsonNode.Parse(plain)!;if(bundle["version"]!.GetValue<int>()!=1||Guid.Parse(bundle["sourceCompanyId"]!.GetValue<string>())!=Rustica)throw new InvalidOperationException("SOURCE_ENVELOPE_MISMATCH");
   var tables=bundle["tables"]!.AsObject();var sourceCounts=tables.ToDictionary(p=>p.Key,p=>p.Value!.AsArray().Count);
   Remap(tables,company);tables["platform_access.companies"]!.AsArray().Single()!["Code"]="RUSTICA";
   foreach(var row in tables["platform_access.pos_terminals"]!.AsArray().OfType<JsonObject>())row["CredentialHash"]=Convert.ToHexString(SHA256.HashData(RandomNumberGenerator.GetBytes(32))).ToLowerInvariant();
   foreach(var row in tables["platform_access.branch_central_connections"]!.AsArray().OfType<JsonObject>())row["IsActive"]=false;
   using var protection=Protection(keys,"Carnicerias.Cloud."+tenant,false);var provider=protection.GetRequiredService<IDataProtectionProvider>();TransformSecrets(tables,provider,false);
   await using var c=new NpgsqlConnection(parsed.ConnectionString);await c.OpenAsync();await using var tx=await c.BeginTransactionAsync();
   var binding=await Read(c,tx,"SELECT COALESCE(jsonb_agg(to_jsonb(i)),'[]'::jsonb)::text FROM saas_control.tenant_installations i WHERE i.\"CompanyId\"=@company",company);
   if(binding.Count!=1||binding[0]!["TenantId"]!.GetValue<string>()!=tenant.ToString()||binding[0]!["Code"]!.GetValue<string>()!="RUSTICA"||binding[0]!["IntegrationTransferHash"] is not null)throw new InvalidOperationException("TARGET_NOT_FRESH_INSTALLATION");
   await using(var owner=new NpgsqlCommand("SELECT pg_get_userbyid(datdba) FROM pg_database WHERE datname=current_database()",c,tx))if((string)(await owner.ExecuteScalarAsync())! != names.OwnerRole)throw new InvalidOperationException("TARGET_OWNER_MISMATCH");
   foreach(var table in new[]{"pos_sales.confirmed_sales","platform_access.branches","payments_cash.cashier_shifts"}){
    await using var count=new NpgsqlCommand("SELECT count(*) FROM "+Table(table),c,tx);if((long)(await count.ExecuteScalarAsync())! !=0)throw new InvalidOperationException("TARGET_ALREADY_HAS_BUSINESS_DATA");
   }
   var seedUsers=await Read(c,tx,"SELECT jsonb_agg(to_jsonb(x))::text FROM platform_access.users x");if(seedUsers.Count!=1||seedUsers[0]!["Username"]!.GetValue<string>()!="saas-admin")throw new InvalidOperationException("TARGET_ADMIN_MISMATCH");
   var seedPermissions=await Read(c,tx,"SELECT jsonb_agg(to_jsonb(x))::text FROM platform_access.permissions x");
   var permissions=tables["platform_access.permissions"]!.AsArray();var codes=permissions.Select(p=>p!["Code"]!.GetValue<string>()).ToHashSet(StringComparer.Ordinal);
   var adminRole=tables["platform_access.roles"]!.AsArray().Single(r=>r!["Code"]!.GetValue<string>()=="administrator")!["Id"]!.GetValue<string>();
   foreach(var permission in seedPermissions.OfType<JsonObject>().Where(p=>!codes.Contains(p["Code"]!.GetValue<string>()))){permissions.Add(permission.DeepClone());tables["platform_access.role_permissions"]!.AsArray().Add(new JsonObject{["RoleId"]=adminRole,["PermissionId"]=permission["Id"]!.DeepClone()});}
   tables["platform_access.users"]!.AsArray().Add(seedUsers[0]!.DeepClone());
   tables["platform_access.user_assignments"]!.AsArray().Add(new JsonObject{["Id"]=Guid.NewGuid(),["UserId"]=seedUsers[0]!["Id"]!.DeepClone(),["RoleId"]=adminRole,["CompanyId"]=company,["BranchId"]=null});
   if(tables["platform_access.users"]!.AsArray().Any(u=>u!["IsManufacturer"]!.GetValue<bool>()))throw new InvalidOperationException("MANUFACTURER_ACCOUNT_NOT_ALLOWED");
   var targetTables=await Read(c,tx,"SELECT jsonb_agg(table_schema||'.'||table_name)::text FROM information_schema.tables WHERE table_type='BASE TABLE' AND table_schema=ANY(ARRAY['platform_access','catalog_pricing','inventory','pos_sales','payments_cash','customers_credit','payment_config'])");
   // Restricted to a newly provisioned RUSTICA database; atomic import permits cyclic historical FK references.
   await Exec(c,tx,"SET LOCAL session_replication_role='replica';SET LOCAL ROLE "+Quote(names.OwnerRole));
   foreach(var table in targetTables.Select(x=>x!.GetValue<string>()))await Exec(c,tx,"DELETE FROM "+Table(table));
   foreach(var(table,node)in tables){var rows=node!.AsArray();if(rows.Count==0)continue;var quoted=Table(table);
    var columns=rows.OfType<JsonObject>().SelectMany(x=>x.Select(p=>p.Key)).Distinct(StringComparer.Ordinal).ToArray();
    var selected=string.Join(",",columns.Select(Quote));await using var insert=new NpgsqlCommand("INSERT INTO "+quoted+" ("+selected+") SELECT "+selected+" FROM jsonb_populate_recordset(NULL::"+quoted+",@rows::jsonb)",c,tx);insert.CommandTimeout=120;insert.Parameters.AddWithValue("rows",rows.ToJsonString());await insert.ExecuteNonQueryAsync();
   }
   await Exec(c,tx,"RESET ROLE;SET LOCAL session_replication_role='origin'");
   await Exec(c,tx,ValidateForeignKeysSql);
   var counts=new JsonObject();foreach(var(table,node)in tables){await using var cmd=new NpgsqlCommand("SELECT count(*) FROM "+Table(table),c,tx);var actual=(long)(await cmd.ExecuteScalarAsync())!;if(actual!=node!.AsArray().Count)throw new InvalidOperationException("TARGET_COUNT_MISMATCH:"+table);counts[table]=actual;await VerifyRows(c,tx,table,node.AsArray());}
   foreach(var(table,purpose)in Purposes){if(tables[table] is not JsonArray rows)continue;foreach(var row in rows.OfType<JsonObject>())foreach(var field in row.Where(f=>f.Key.StartsWith("Protected",StringComparison.Ordinal)&&f.Value is not null)){var clear=provider.CreateProtector(purpose).Unprotect(Convert.FromHexString(field.Value!.GetValue<string>()[2..]));CryptographicOperations.ZeroMemory(clear);}}
   await using(var mark=new NpgsqlCommand("UPDATE saas_control.tenant_installations SET \"IntegrationTransferHash\"=@hash WHERE \"TenantId\"=@tenant",c,tx)){mark.Parameters.AddWithValue("hash",hash);mark.Parameters.AddWithValue("tenant",tenant);await mark.ExecuteNonQueryAsync();}
   await tx.CommitAsync();await File.WriteAllTextAsync(evidence,JsonSerializer.Serialize(new{tenantId=tenant,companyId=company,code="RUSTICA",envelopeSha256=hash,sourceCounts,targetCounts=counts,foreignKeysVerified=true,rowsVerified=true,credentialsReprotected=true,sessionsImported=false,sourceUnchanged=true},ReportOptions));
   Console.WriteLine(JsonSerializer.Serialize(new{imported="RUSTICA",tables=tables.Count,foreignKeysVerified=true,credentialsReprotected=true}));
  }finally{CryptographicOperations.ZeroMemory(plain);}
 }
 private static async Task VerifyRows(NpgsqlConnection c,NpgsqlTransaction tx,string table,JsonArray rows)
 {
  if(rows.Count==0)return;var columns=rows[0]!.AsObject().Select(p=>p.Key).ToArray();
  await using var pk=new NpgsqlCommand("SELECT jsonb_agg(a.attname ORDER BY k.n)::text FROM pg_index i CROSS JOIN LATERAL unnest(i.indkey) WITH ORDINALITY k(attnum,n) JOIN pg_attribute a ON a.attrelid=i.indrelid AND a.attnum=k.attnum WHERE i.indrelid=@table::regclass AND i.indisprimary",c,tx);pk.Parameters.AddWithValue("table",Table(table));
  var keys=JsonNode.Parse((string)(await pk.ExecuteScalarAsync())!)!.AsArray().Select(x=>x!.GetValue<string>()).ToArray();
  var join=string.Join(" AND ",keys.Select(k=>"t."+Quote(k)+"=e."+Quote(k)));
  var actual="ROW("+string.Join(",",columns.Select(k=>"t."+Quote(k)))+")";var expected="ROW("+string.Join(",",columns.Select(k=>"e."+Quote(k)))+")";
  await using var check=new NpgsqlCommand("SELECT count(*) FROM jsonb_populate_recordset(NULL::"+Table(table)+",@rows::jsonb) e LEFT JOIN "+Table(table)+" t ON "+join+" WHERE t."+Quote(keys[0])+" IS NULL OR "+actual+" IS DISTINCT FROM "+expected,c,tx);check.CommandTimeout=120;check.Parameters.AddWithValue("rows",rows.ToJsonString());
  if((long)(await check.ExecuteScalarAsync())! !=0)throw new InvalidOperationException("TARGET_ROWS_DIFFER:"+table);
 }
 private const string ValidateForeignKeysSql="""
 DO $$ DECLARE fk record; joins text; nonnull text; invalid bigint; BEGIN
 FOR fk IN SELECT c.conname,c.conrelid::regclass AS child,c.confrelid::regclass AS parent,c.conkey,c.confkey,c.conrelid,c.confrelid
 FROM pg_constraint c JOIN pg_class t ON t.oid=c.conrelid JOIN pg_namespace n ON n.oid=t.relnamespace
 WHERE c.contype='f' AND n.nspname IN ('platform_access','catalog_pricing','inventory','pos_sales','payments_cash','customers_credit','payment_config','saas_control') LOOP
 SELECT string_agg(format('c.%I=p.%I',a.attname,b.attname),' AND ' ORDER BY k.ord),string_agg(format('c.%I IS NOT NULL',a.attname),' AND ' ORDER BY k.ord)
 INTO joins,nonnull FROM unnest(fk.conkey,fk.confkey) WITH ORDINALITY AS k(childcol,parentcol,ord)
 JOIN pg_attribute a ON a.attrelid=fk.conrelid AND a.attnum=k.childcol JOIN pg_attribute b ON b.attrelid=fk.confrelid AND b.attnum=k.parentcol;
 EXECUTE format('SELECT count(*) FROM %s c WHERE %s AND NOT EXISTS(SELECT 1 FROM %s p WHERE %s)',fk.child,nonnull,fk.parent,joins) INTO invalid;
 IF invalid<>0 THEN RAISE EXCEPTION 'Migration foreign key validation failed: %',fk.conname USING ERRCODE='23503';END IF;
 END LOOP; END $$;
 """;
}
