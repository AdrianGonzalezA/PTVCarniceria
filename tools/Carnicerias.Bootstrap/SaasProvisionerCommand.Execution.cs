using System.Text.Json;
using Carnicerias.Infrastructure;
using Carnicerias.PlatformAccess;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Carnicerias.Bootstrap;

internal static partial class SaasProvisionerCommand
{
    private static async Task ExecuteJobAsync(NpgsqlConnection cluster,string controlConnection,SaasTenantSpecification spec,CancellationToken ct)
    {
        var id=spec.TenantId.ToString("N");var privateDirectory="/provisioning/"+id;
        SaasProvisioningFiles.PrivateDirectory(privateDirectory);SaasProvisioningFiles.PrivateDirectory("/tenant-keys/"+id);
        SaasProvisioningFiles.WriteOnce(privateDirectory+"/identity.json",JsonSerializer.Serialize(new{spec.RequestId,spec.TenantId,spec.CompanyId,spec.Code}));
        var ownerPassword=SaasProvisioningFiles.Password(privateDirectory+"/owner.password");
        var runtimePassword=SaasProvisioningFiles.Password(privateDirectory+"/runtime.password");
        var ownerConnection=await SaasTenantDatabase.EnsureAsync(cluster,spec,ownerPassword,runtimePassword,ct);
        var registration=await SaasTenantSeed.InitializeAsync(spec,ownerConnection,ct);
        await GrantRuntimeAsync(ownerConnection,spec.TenantId,ct);
        var names=SaasTenantResourceNames.For(spec.TenantId);
        var runtimeConnection=new NpgsqlConnectionStringBuilder{Host="db",Port=5432,Database=names.Database,
            Username=names.RuntimeRole,Password=runtimePassword,MaxPoolSize=20,Timeout=15,CommandTimeout=30}.ConnectionString;
        await using(var runtime=new NpgsqlConnection(runtimeConnection)){await runtime.OpenAsync(ct);}
        SaasProvisioningFiles.WriteOnce("/resources/"+id+".connection",runtimeConnection);
        var manifest=new{tenantId=spec.TenantId,resource=new{connectionSecretReference=names.ConnectionReference,
            connectionStringFile="/run/tenant-resources/"+id+".connection",dataProtectionKeyReference=names.KeyReference,
            dataProtectionKeysPath="/tenant-keys/"+id,integrationsEnabled=false}};
        SaasProvisioningFiles.WriteOnce("/resources/"+id+".json",JsonSerializer.Serialize(manifest));
        // Publication happens only after the local installation, runtime login and private resources are ready.
        await using var local=new PlatformAccessDbContext(new DbContextOptionsBuilder<PlatformAccessDbContext>().UseNpgsql(ownerConnection).Options);
        await using var control=new PlatformAccessDbContext(new DbContextOptionsBuilder<PlatformAccessDbContext>().UseNpgsql(controlConnection).Options);
        await new TenantDirectoryStore(control).RegisterFromVerifiedInstallationAsync(local,registration,DateTimeOffset.UtcNow,ct);
    }
    private static async Task GrantRuntimeAsync(string ownerConnection,Guid tenantId,CancellationToken ct)
    {
        var names=SaasTenantResourceNames.For(tenantId);var role=SaasTenantDatabase.Quote(names.RuntimeRole);
        await using var connection=new NpgsqlConnection(ownerConnection);await connection.OpenAsync(ct);
        foreach(var schema in new[]{"platform_access","catalog_pricing","inventory","pos_sales","payments_cash","customers_credit","payment_config"})
        {
            await SaasTenantDatabase.ExecuteAsync(connection,"GRANT USAGE ON SCHEMA "+schema+" TO "+role+"; GRANT SELECT,INSERT,UPDATE,DELETE ON ALL TABLES IN SCHEMA "+schema+" TO "+role+
                "; GRANT USAGE,SELECT,UPDATE ON ALL SEQUENCES IN SCHEMA "+schema+" TO "+role+
                "; ALTER DEFAULT PRIVILEGES IN SCHEMA "+schema+" GRANT SELECT,INSERT,UPDATE,DELETE ON TABLES TO "+role,ct);
        }
        await SaasTenantDatabase.ExecuteAsync(connection,"GRANT USAGE ON SCHEMA saas_control TO "+role+
            "; GRANT SELECT ON saas_control.tenant_installations,saas_control.tenant_directory,public.\"__EFMigrationsHistory\" TO "+role+
            "; REVOKE ALL ON DATABASE "+SaasTenantDatabase.Quote(names.Database)+" FROM PUBLIC; GRANT CONNECT ON DATABASE "+SaasTenantDatabase.Quote(names.Database)+" TO "+role+
            "; REVOKE CREATE ON SCHEMA public FROM PUBLIC",ct);
    }
}
