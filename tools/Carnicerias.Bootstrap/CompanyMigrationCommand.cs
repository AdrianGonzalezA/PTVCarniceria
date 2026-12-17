using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
namespace Carnicerias.Bootstrap;
internal static partial class CompanyMigrationCommand
{
 private static readonly JsonSerializerOptions ReportOptions=new(){WriteIndented=true};
 internal static readonly Guid Rustica=Guid.Parse("102ee262-53e1-48ed-9756-7c2c84bccb44");
 private static readonly string[] Schemas=["platform_access","catalog_pricing","inventory","pos_sales","payments_cash","customers_credit","payment_config"];
 private static readonly HashSet<string> Transient=["platform_access.sessions","payments_cash.clover_oauth_attempts"];
 private static readonly Dictionary<string,(string Table,string Column,string ParentColumn)> Owners=new()
 {
 ["payments_cash.sale_payment_events"]=("payments_cash.sale_payment_processes","SaleCheckoutId","Id"),
 ["payments_cash.sale_payment_instruments"]=("payments_cash.sale_payment_processes","SaleCheckoutId","Id"),
 ["payments_cash.sale_payments"]=("pos_sales.confirmed_sales","SaleId","Id"),
 ["customers_credit.collection_payments"]=("customers_credit.collection_receipts","ReceiptId","Id"),
 ["pos_sales.sale_return_lines"]=("pos_sales.sale_returns","SaleReturnId","Id"),
 ["pos_sales.sale_return_refunds"]=("pos_sales.sale_returns","SaleReturnId","Id"),
 ["pos_sales.fiscal_document_snapshots"]=("pos_sales.fiscal_documents","FiscalDocumentId","Id"),
 ["pos_sales.fiscal_document_vat_lines"]=("pos_sales.fiscal_documents","FiscalDocumentId","Id")
 };
 private static readonly Dictionary<string,string> Purposes=new()
 {
 ["platform_access.arca_company_settings"]="Carnicerias.Arca.Pfx.v1",
 ["platform_access.arca_registry_settings"]="Carnicerias.Arca.Registry.Pfx.v1",
 ["payments_cash.mercado_pago_gateway_settings"]="Carnicerias.MercadoPago.Credentials.v1",
 ["payments_cash.clover_gateway_settings"]="Carnicerias.Clover.Credentials.v1"
 };
 internal static string Quote(string value)=>"\""+value.Replace("\"","\"\"",StringComparison.Ordinal)+"\"";
 private static string Table(string value){var p=value.Split('.');if(p.Length!=2||!Schemas.Contains(p[0])||p.Any(v=>v.Any(c=>!char.IsAsciiLetterLower(c)&&c!='_')))throw new InvalidOperationException("MIGRATION_TABLE_INVALID");return Quote(p[0])+"."+Quote(p[1]);}
 private static async Task<JsonArray> Read(NpgsqlConnection c,NpgsqlTransaction? tx,string sql,Guid? company=null)
 {await using var cmd=new NpgsqlCommand(sql,c,tx);cmd.CommandTimeout=120;if(company is {} id)cmd.Parameters.AddWithValue("company",id);return JsonNode.Parse((string)(await cmd.ExecuteScalarAsync()??"[]"))!.AsArray();}
 private static async Task Exec(NpgsqlConnection c,NpgsqlTransaction tx,string sql)
 {await using var cmd=new NpgsqlCommand(sql,c,tx);cmd.CommandTimeout=120;await cmd.ExecuteNonQueryAsync();}
 private static ServiceProvider Protection(string dir,string app,bool readOnly)
 {var services=new ServiceCollection();var dp=services.AddDataProtection().SetApplicationName(app).PersistKeysToFileSystem(new DirectoryInfo(dir));if(readOnly)dp.DisableAutomaticKeyGeneration();return services.BuildServiceProvider();}
 private static void TransformSecrets(JsonObject tables,IDataProtectionProvider provider,bool exporting)
 {
 foreach(var(table,purpose)in Purposes){if(tables[table] is not JsonArray rows)continue;
 foreach(var row in rows.OfType<JsonObject>())foreach(var item in row.ToArray()){
 if(!item.Key.StartsWith("Protected",StringComparison.Ordinal)||item.Value is null)continue;
 var bytes=exporting?Convert.FromHexString(item.Value.GetValue<string>()[2..]):Convert.FromBase64String(item.Value.GetValue<string>());
 try{var protector=provider.CreateProtector(purpose);var result=exporting?protector.Unprotect(bytes):protector.Protect(bytes);
 try{row[item.Key]=exporting?Convert.ToBase64String(result):"\\x"+Convert.ToHexString(result).ToLowerInvariant();}finally{CryptographicOperations.ZeroMemory(result);}}
 finally{CryptographicOperations.ZeroMemory(bytes);}
 }}}
 public static async Task<int> RunAsync(string[] args)
 {
 try{if(args is ["export-company-saas",var key,var output,var report])await ExportAsync(key,output,report);
 else if(args is ["move-clover-saas",var identity,var sourceKeys,var targetKeys])await MoveCloverAsync(identity,sourceKeys,targetKeys);
 else if(args is ["import-company-saas",var privateKey,var input,var target,var keys,var evidence])await ImportAsync(privateKey,input,target,keys,evidence);else return 2;return 0;}
 catch(Exception e)when(e is not OperationCanceledException){Console.Error.WriteLine("Migration failed: "+e.GetType().Name+" "+(e is PostgresException pg?pg.SqlState:e is InvalidOperationException?e.Message:"DETAILS_REDACTED"));return 1;}
 }
 private static async Task ExportAsync(string publicKey,string output,string report)
 {
 if(!OperatingSystem.IsWindows())throw new InvalidOperationException("SOURCE_WINDOWS_REQUIRED");
 var parsed=new NpgsqlConnectionStringBuilder(Environment.GetEnvironmentVariable("CARNICERIAS_CLOUD_SOURCE_CONNECTION_STRING"));
 if(parsed.Host!="127.0.0.1"||parsed.Port!=55433||parsed.Database!="carnicerias_test_visual")throw new InvalidOperationException("SOURCE_NOT_AUTHORIZED");
 parsed.Options="-c default_transaction_read_only=on";
 await using var c=new NpgsqlConnection(parsed.ConnectionString);await c.OpenAsync();await using var tx=await c.BeginTransactionAsync(IsolationLevel.RepeatableRead);
 var metadata=await Read(c,tx,"SELECT COALESCE(jsonb_agg(x),'[]'::jsonb)::text FROM (SELECT table_schema||'.'||table_name AS name,jsonb_agg(column_name ORDER BY ordinal_position) AS columns FROM information_schema.columns WHERE table_schema=ANY(ARRAY['platform_access','catalog_pricing','inventory','pos_sales','payments_cash','customers_credit','payment_config']) GROUP BY table_schema,table_name ORDER BY 1)x");
 var tables=new JsonObject();var excluded=new JsonObject();
 foreach(var item in metadata.OfType<JsonObject>()){
 var name=item["name"]!.GetValue<string>();var columns=item["columns"]!.AsArray().Select(x=>x!.GetValue<string>()).ToArray();var quoted=Table(name);
 if(Transient.Contains(name)){excluded[name]="Ephemeral session/OAuth credentials require renewal";continue;}
 string predicate;
 if(name=="platform_access.companies")predicate="r.\"Id\"=@company";
 else if(name=="platform_access.users")predicate="r.\"CompanyId\"=@company OR r.\"CompanyId\" IS NULL";
 else if(columns.Contains("CompanyId"))predicate="r.\"CompanyId\"=@company";
 else if(name.StartsWith("payment_config.",StringComparison.Ordinal)||name is "platform_access.roles" or "platform_access.permissions" or "platform_access.role_permissions")predicate="true";
 else if(Owners.TryGetValue(name,out var owner))predicate="EXISTS(SELECT 1 FROM "+Table(owner.Table)+" p WHERE p."+Quote(owner.ParentColumn)+"=r."+Quote(owner.Column)+" AND p.\"CompanyId\"=@company)";
 else throw new InvalidOperationException("UNCLASSIFIED_TABLE:"+name);
 var rows=await Read(c,tx,"SELECT COALESCE(jsonb_agg(to_jsonb(r)),'[]'::jsonb)::text FROM "+quoted+" r WHERE "+predicate,Rustica);
 if(name=="platform_access.users")foreach(var row in rows.OfType<JsonObject>())if(row["CompanyId"] is null){row["CompanyId"]=Rustica;row["IsManufacturer"]=false;row["IsActive"]=false;}
 tables[name]=rows;
 }
 var company=tables["platform_access.companies"]!.AsArray().Single()!;if(company["Id"]!.GetValue<string>()!=Rustica.ToString())throw new InvalidOperationException("SOURCE_COMPANY_MISMATCH");
 var manifest=new JsonObject{["version"]=1,["sourceCompanyId"]=Rustica,["exportedAtUtc"]=DateTimeOffset.UtcNow,["tables"]=tables,["excluded"]=excluded};
 var counts=new JsonObject(tables.Select(p=>KeyValuePair.Create<string,JsonNode?>(p.Key,JsonValue.Create(p.Value!.AsArray().Count))));
 using var protection=Protection(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ASP.NET","DataProtection-Keys"),"Carnicerias.Fiscal",true);
 TransformSecrets(tables,protection.GetRequiredService<IDataProtectionProvider>(),true);
 var plain=JsonSerializer.SerializeToUtf8Bytes(manifest);
 try{using var rsa=RSA.Create();rsa.ImportFromPem(await File.ReadAllTextAsync(publicKey));var data=CloudIntegrationEnvelope.Seal(plain,rsa);await using var file=new FileStream(output,FileMode.CreateNew,FileAccess.Write,FileShare.None);await JsonSerializer.SerializeAsync(file,data);}finally{CryptographicOperations.ZeroMemory(plain);}
 await tx.CommitAsync();await File.WriteAllTextAsync(report,JsonSerializer.Serialize(new{sourceCompanyId=Rustica,counts,excluded,envelopeSha256=Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(output))).ToLowerInvariant()},ReportOptions));
 Console.WriteLine(JsonSerializer.Serialize(new{exportedCompany=Rustica,tables=tables.Count,rows=counts.Sum(p=>p.Value!.GetValue<int>())}));
 }
}
