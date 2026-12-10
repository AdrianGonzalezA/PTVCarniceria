using Microsoft.Extensions.Configuration;
using Carnicerias.PlatformAccess;
using Npgsql;

namespace Carnicerias.Api.Cloud;

/// <summary>Opt-in lab binding. A cloud installation never falls back to local connection settings.</summary>
public sealed class CloudTenantSettings
{
    private CloudTenantSettings(Guid tenantId, Guid companyId, string code, string connectionString, string keysPath, bool integrationsEnabled, bool directoryEnabled, TenantDirectoryRegistration? directoryRegistration = null)
    {
        TenantId = tenantId; CompanyId = companyId; Code = code; DirectoryRegistration = directoryRegistration;
        ConnectionString = connectionString; DataProtectionKeysPath = keysPath; IntegrationsEnabled = integrationsEnabled; DirectoryEnabled = directoryEnabled;
    }

    internal static CloudTenantSettings FromDirectory(TenantDirectoryRegistration entry, string connection, string keys, bool integrations)
        => new(entry.TenantId, entry.CompanyId, entry.Code, connection, keys, integrations, true, entry);

    public TenantDirectoryRegistration? DirectoryRegistration { get; }
    public bool DirectoryEnabled { get; }
    public string ConnectionSecretReference => DirectoryRegistration?.ConnectionSecretReference ?? Code.ToLowerInvariant() + "-runtime-connection";
    public string DataProtectionKeyReference => DirectoryRegistration?.DataProtectionKeyReference ?? Code.ToLowerInvariant() + "-data-protection";
    public bool IntegrationsEnabled { get; }
    public Guid TenantId { get; }
    public Guid CompanyId { get; }
    public string Code { get; }
    public string ConnectionString { get; }
    public string DataProtectionKeysPath { get; }

    public static CloudTenantSettings? FromConfiguration(IConfiguration configuration, Func<string, string>? readSecret = null)
    {
        if (!configuration.GetValue<bool>("CloudTenant:Enabled")) return null;
        var section = configuration.GetSection("CloudTenant");
        var code = section["Code"] ?? "";
        var secretPath = section["ConnectionStringFile"] ?? "";
        var keysPath = section["DataProtectionKeysPath"] ?? "";
        if (!Guid.TryParse(section["TenantId"], out var tenantId) || tenantId == Guid.Empty ||
            !Guid.TryParse(section["CompanyId"], out var companyId) || companyId == Guid.Empty ||
            code.Length is < 2 or > 40 || code.Any(c => !char.IsAsciiLetterUpper(c) && !char.IsAsciiDigit(c) && c != '-') ||
            !Path.IsPathFullyQualified(secretPath) || !Path.IsPathFullyQualified(keysPath))
            throw new InvalidOperationException("Cloud tenant configuration is incomplete.");

        var connectionString = (readSecret ?? File.ReadAllText)(secretPath).Trim();
        NpgsqlConnectionStringBuilder connection;
        try { connection = new NpgsqlConnectionStringBuilder(connectionString); }
        catch (ArgumentException) { throw new InvalidOperationException("Cloud database configuration is invalid."); }
        // This first lab deployment has one explicit database/service and a runtime-only role.
        if (connection.Host != "db" || connection.Port != 5432 ||
            connection.Database != "carnicerias_saas_dev" || connection.Username != "carnicerias_saas_app" ||
            string.IsNullOrWhiteSpace(connection.Password))
            throw new InvalidOperationException("Cloud database configuration does not match the isolated lab.");

        return new CloudTenantSettings(tenantId, companyId, code, connectionString, keysPath, section.GetValue<bool>("IntegrationsEnabled"), section.GetValue<bool>("DirectoryEnabled"));
    }
}
