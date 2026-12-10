using Carnicerias.Api.Cloud;
using Carnicerias.PlatformAccess;
using Microsoft.Extensions.Configuration;

namespace Carnicerias.ArchitectureTests;

public sealed class CloudTenantResourceTests
{
    [Fact]
    public void RuntimeResourcesMustMatchBothRegisteredReferences()
    {
        var entry = Registration("TORITO");
        var resource = Resource("torito", "carnicerias_saas_dev");
        var settings = resource.Bind(entry, _ => Connection("carnicerias_saas_dev"));
        Assert.Equal(entry.TenantId, settings.TenantId);
        Assert.Equal(entry.CompanyId, settings.CompanyId);
        Assert.Equal("carnicerias_saas_dev", new Npgsql.NpgsqlConnectionStringBuilder(settings.ConnectionString).Database);
        Assert.Throws<InvalidOperationException>(() => Resource("otra", "other").Bind(entry, _ => Connection("other")));
    }

    [Theory]
    [InlineData("Host=db;Database=carnicerias_test_visual;Username=carnicerias_saas_app;Password=fake")]
    [InlineData("Host=db;Database=postgres;Username=carnicerias_saas_app;Password=fake")]
    [InlineData("Host=db;Database=carnicerias_saas_dev;Username=postgres;Password=fake")]
    [InlineData("Host=db;Database=carnicerias_saas_dev;Username=carnicerias_saas_owner;Password=fake")]
    public void ResourceCannotSelectDemoMaintenanceOrOwner(string connection)
        => Assert.Throws<InvalidOperationException>(() => Resource("torito", "dev").Bind(Registration("TORITO"), _ => connection));

    [Fact]
    public void ContextCannotBeReboundEvenToSameTenant()
    {
        var tenant = Resource("torito", "dev").Bind(Registration("TORITO"), _ => Connection("carnicerias_saas_dev"));
        var context = new CloudTenantRequestContext();
        context.Bind(tenant);
        Assert.Same(tenant, context.Tenant);
        Assert.Throws<InvalidOperationException>(() => context.Bind(tenant));
    }

    [Fact]
    public void TwoContextsSelectIndependentConnections()
    {
        var a = new CloudTenantRequestContext(); var b = new CloudTenantRequestContext();
        a.Bind(Resource("torito", "a").Bind(Registration("TORITO"), _ => Connection("carnicerias_saas_a")));
        b.Bind(Resource("otra", "b").Bind(Registration("OTRA"), _ => Connection("carnicerias_saas_b")));
        Assert.NotEqual(a.Tenant.TenantId, b.Tenant.TenantId);
        Assert.NotEqual(a.Tenant.ConnectionString, b.Tenant.ConnectionString);
        Assert.NotEqual(a.Tenant.DataProtectionKeysPath, b.Tenant.DataProtectionKeysPath);
    }

    [Fact]
    public void RouterIsDisabledUnlessExplicitlyConfigured()
        => Assert.Null(CloudTenantRouterOptions.FromConfiguration(new ConfigurationBuilder().Build(), null));

    [Fact]
    public void CentralFiscalAndSchemaBindingMustMatchLocalInstallation()
    {
        var local = Registration("TORITO");
        var changedCuit = new TenantDirectoryRegistration(local.TenantId, local.CompanyId, local.Code, local.DisplayName,
            "20111111112", local.ConnectionSecretReference, local.DataProtectionKeyReference, local.SchemaVersion);
        var changedSchema = new TenantDirectoryRegistration(local.TenantId, local.CompanyId, local.Code, local.DisplayName,
            local.IssuerCuit, local.ConnectionSecretReference, local.DataProtectionKeyReference, "20261210120000_NextSchema");
        Assert.True(TenantDirectoryBinding.MatchesRegistration(local, local));
        Assert.False(TenantDirectoryBinding.MatchesRegistration(local, changedCuit));
        Assert.False(TenantDirectoryBinding.MatchesRegistration(local, changedSchema));
    }

    [Fact]
    public void RoutedSettingsPreserveOperatorReferencesRatherThanDerivingThemFromCode()
    {
        var local = Registration("TORITO");
        var entry = new TenantDirectoryRegistration(local.TenantId, local.CompanyId, local.Code, local.DisplayName,
            local.IssuerCuit, "resource-001", "keyring-001", local.SchemaVersion);
        var resource = Resource("torito", "dev") with
        { ConnectionSecretReference = "resource-001", DataProtectionKeyReference = "keyring-001" };
        var settings = resource.Bind(entry, _ => Connection("carnicerias_saas_dev"));
        Assert.Equal("resource-001", settings.ConnectionSecretReference);
        Assert.Equal("keyring-001", settings.DataProtectionKeyReference);
        Assert.Same(entry, settings.DirectoryRegistration);
    }

    internal static TenantDirectoryRegistration Registration(string code) => new(Guid.NewGuid(), Guid.NewGuid(),
        code, code, "30710106513", code.ToLowerInvariant() + "-runtime-connection",
        code.ToLowerInvariant() + "-data-protection", "20261207210306_AllowPieceSaleReturnEvents");
    internal static CloudTenantResource Resource(string prefix, string databaseName) => new(
        prefix + "-runtime-connection", Path.GetFullPath("fake-" + prefix + "-" + databaseName + ".connection"),
        prefix + "-data-protection", Path.GetFullPath("fake-keys-" + prefix), false);
    private static string Connection(string db) => "Host=db;Database=" + db + ";Username=carnicerias_saas_app;Password=fake";
}
