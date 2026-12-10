using Carnicerias.PlatformAccess;
using Npgsql;

namespace Carnicerias.Api.Cloud;

/// <summary>Operator-owned allowlist entry, never supplied by a request.</summary>
public sealed record CloudTenantResource(string ConnectionSecretReference, string ConnectionStringFile,
    string DataProtectionKeyReference, string DataProtectionKeysPath, bool IntegrationsEnabled)
{
    public CloudTenantSettings Bind(TenantDirectoryRegistration entry, Func<string, string>? readSecret = null)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (entry.ConnectionSecretReference != ConnectionSecretReference ||
            entry.DataProtectionKeyReference != DataProtectionKeyReference ||
            !Path.IsPathFullyQualified(ConnectionStringFile) || !Path.IsPathFullyQualified(DataProtectionKeysPath))
            throw new InvalidOperationException("Tenant resources are not authorized.");
        return CloudTenantSettings.FromDirectory(entry, ReadConnection(readSecret), Path.GetFullPath(DataProtectionKeysPath), IntegrationsEnabled);
    }

    internal string ReadConnection(Func<string, string>? readSecret = null)
    {
        var text = (readSecret ?? File.ReadAllText)(ConnectionStringFile).Trim();
        NpgsqlConnectionStringBuilder connection;
        try { connection = new(text); }
        catch (ArgumentException) { throw new InvalidOperationException("Invalid tenant database resource."); }
        if (string.IsNullOrWhiteSpace(connection.Host) || string.IsNullOrWhiteSpace(connection.Database) ||
            connection.Database is "carnicerias_test_visual" or "postgres" or "template0" or "template1" ||
            connection.Username is null || !connection.Username.EndsWith("_app", StringComparison.Ordinal) ||
            string.IsNullOrWhiteSpace(connection.Password) || connection.PersistSecurityInfo || connection.IncludeErrorDetail)
            throw new InvalidOperationException("Tenant runtime database resource is not permitted.");
        return text;
    }

    public override string ToString() => nameof(CloudTenantResource);
}
