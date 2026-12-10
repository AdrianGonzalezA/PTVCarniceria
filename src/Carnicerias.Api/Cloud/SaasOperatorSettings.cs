using Npgsql;

namespace Carnicerias.Api.Cloud;

public sealed class SaasOperatorSettings(string connectionString)
{
    public string ConnectionString { get; } = connectionString;
    public static SaasOperatorSettings? FromConfiguration(IConfiguration configuration, Func<string,string>? readSecret = null)
    {
        if(!configuration.GetValue<bool>("SaasOperator:Enabled"))return null;
        var file=configuration["SaasOperator:ConnectionStringFile"];
        if(!configuration.GetValue<bool>("CloudTenant:RoutingEnabled")||string.IsNullOrWhiteSpace(file)||!Path.IsPathFullyQualified(file))
            throw new InvalidOperationException("SaaS operator control connection is required.");
        var text=(readSecret??File.ReadAllText)(file).Trim();
        var connection=new NpgsqlConnectionStringBuilder(text);
        if(connection.Host!="db"||connection.Port!=5432||connection.Database!="carnicerias_saas_dev"||
            connection.Username!="carnicerias_saas_control_api"||string.IsNullOrWhiteSpace(connection.Password))
            throw new InvalidOperationException("SaaS operator connection does not match the isolated control plane.");
        return new(text);
    }
}
