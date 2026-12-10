using Carnicerias.Infrastructure;
using Npgsql;

namespace Carnicerias.Bootstrap;

internal static partial class SaasProvisionerCommand
{
    public static async Task<int> ProbeAsync()
    {
        try
        {
            if(!OperatingSystem.IsLinux())return 1;
            if(!File.Exists("/tmp/saas-provisioner-heartbeat")||File.GetLastWriteTimeUtc("/tmp/saas-provisioner-heartbeat")<DateTime.UtcNow.AddMinutes(-5))return 1;
            foreach(var root in new[]{"/provisioning","/resources","/tenant-keys"})
                if(!Directory.Exists(root)||new DirectoryInfo(root).LinkTarget is not null)return 1;
            var file=Environment.GetEnvironmentVariable("CARNICERIAS_SAAS_PROVISIONER_CONNECTION_FILE")!;
            if(!Path.IsPathFullyQualified(file))return 1;
            var text=File.ReadAllText(file).Trim();var target=new NpgsqlConnectionStringBuilder(text);
            if(target.Host!="db"||target.Port!=5432||target.Database!="carnicerias_saas_dev"||target.Username!="carnicerias_saas_provisioner")return 1;
            await new SaasControlStore(text).PendingJobsAsync();
            await using var connection=new NpgsqlConnection(text);await connection.OpenAsync();
            await using var command=new NpgsqlCommand("""
                SELECT has_column_privilege(current_user,'saas_operator.tenant_provisioning_jobs','Status','UPDATE')
                    AND has_column_privilege(current_user,'saas_operator.tenant_provisioning_jobs','Attempts','UPDATE')
                    AND has_table_privilege(current_user,'saas_control.tenant_directory','INSERT')
                    AND has_table_privilege(current_user,'saas_control.tenant_directory','UPDATE')
                """,connection);
            return (bool)(await command.ExecuteScalarAsync())! ? 0 : 1;
        }
        catch(Exception){return 1;}
    }
}
