using System.Text.Json;
using Carnicerias.PlatformAccess;
using Npgsql;

namespace Carnicerias.Api.Cloud;

/// <summary>Only worker-published, UUID-addressed resources can extend the routing allowlist.</summary>
public sealed class CloudTenantDynamicResources(string directory,string keysDirectory)
{
    public CloudTenantSettings Resolve(TenantDirectoryRegistration entry,Func<string,string>? readFile=null)
    {
        if(!Path.IsPathFullyQualified(directory)||!Path.IsPathFullyQualified(keysDirectory))throw new InvalidOperationException("Dynamic roots are not configured.");
        var names=SaasTenantResourceNames.For(entry.TenantId);var id=entry.TenantId.ToString("N");var path=Path.Combine(directory,id+".json");
        if(readFile is null&&(new FileInfo(path).LinkTarget is not null||new FileInfo(path).Length>16384))
            throw new InvalidOperationException("Invalid dynamic resource manifest.");
        var text=(readFile??File.ReadAllText)(path);
        if(text.Length>16384)throw new InvalidOperationException("Invalid dynamic resource manifest.");
        CloudTenantResource resource;
        try
        {
            using var json=JsonDocument.Parse(text);
            if(json.RootElement.GetProperty("tenantId").GetGuid()!=entry.TenantId)throw new InvalidOperationException("Dynamic identity mismatch.");
            resource=json.RootElement.GetProperty("resource").Deserialize<CloudTenantResource>(JsonSerializerOptions.Web)
                ??throw new InvalidOperationException("Missing dynamic resource.");
        }
        catch(Exception error)when(error is JsonException or KeyNotFoundException or FormatException)
        {throw new InvalidOperationException("Invalid dynamic resource manifest.");}
        if(resource.ConnectionSecretReference!=names.ConnectionReference||resource.DataProtectionKeyReference!=names.KeyReference||
            Path.GetFullPath(resource.ConnectionStringFile)!=Path.Combine(directory,id+".connection")||
            Path.GetFullPath(resource.DataProtectionKeysPath)!=Path.Combine(keysDirectory,id)||
            readFile is null&&(!Directory.Exists(resource.DataProtectionKeysPath)||new DirectoryInfo(resource.DataProtectionKeysPath).LinkTarget is not null||
                new FileInfo(resource.ConnectionStringFile).LinkTarget is not null))throw new InvalidOperationException("Dynamic resource paths do not match tenant identity.");
        var tenant=resource.Bind(entry,readFile);var connection=new NpgsqlConnectionStringBuilder(tenant.ConnectionString);
        if(connection.Host!="db"||connection.Port!=5432||connection.Database!=names.Database||connection.Username!=names.RuntimeRole)
            throw new InvalidOperationException("Dynamic database does not match tenant identity.");
        return tenant;
    }
}
