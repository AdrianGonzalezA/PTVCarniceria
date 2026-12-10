using Carnicerias.Api.Cloud;
using Microsoft.Extensions.Configuration;

namespace Carnicerias.ArchitectureTests;

public sealed class CloudTenantSettingsTests
{
    private static Dictionary<string, string?> Valid() => new()
    {
        ["CloudTenant:Enabled"] = "true",
        ["CloudTenant:TenantId"] = "c90b6477-8dd2-4909-9a9e-c053a9f498db",
        ["CloudTenant:CompanyId"] = "ce12a9c4-7397-4906-a164-804e59fba237",
        ["CloudTenant:Code"] = "TORITO",
        ["CloudTenant:ConnectionStringFile"] = Path.GetFullPath("cloud-test-connection"),
        ["CloudTenant:DataProtectionKeysPath"] = Path.GetFullPath("cloud-test-keys")
    };

    [Fact]
    public void DisabledModePreservesLocalStartupWithoutReadingCloudSecrets()
    {
        var config = new ConfigurationBuilder().Build();
        Assert.Null(CloudTenantSettings.FromConfiguration(config, _ => throw new InvalidOperationException()));
    }

    [Theory]
    [InlineData("CloudTenant:TenantId", "")]
    [InlineData("CloudTenant:CompanyId", "00000000-0000-0000-0000-000000000000")]
    [InlineData("CloudTenant:Code", "wrong code")]
    [InlineData("CloudTenant:ConnectionStringFile", "relative")]
    [InlineData("CloudTenant:DataProtectionKeysPath", "relative")]
    public void IncompleteCloudConfigurationFailsBeforeDatabaseAccess(string key, string value)
    {
        var values = Valid(); values[key] = value;
        var config = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        Assert.Throws<InvalidOperationException>(() => CloudTenantSettings.FromConfiguration(config, _ => Connection));
    }

    private const string Connection = "Host=db;Database=carnicerias_saas_dev;Username=carnicerias_saas_app;Password=fake-test-password";

    [Theory]
    [InlineData("Host=127.0.0.1;Port=55433;Database=carnicerias_test_visual;Username=postgres;Password=fake")]
    [InlineData("Host=db;Database=carnicerias_saas_dev;Username=postgres;Password=fake")]
    [InlineData("Host=db;Database=carnicerias_saas_dev;Username=carnicerias_saas_app")]
    public void CloudCannotFallBackToDemoOrAdministratorCredentials(string connection)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(Valid()).Build();
        Assert.Throws<InvalidOperationException>(() => CloudTenantSettings.FromConfiguration(config, _ => connection));
    }

    [Fact]
    public void TenantAndCompanyAreDistinctExplicitIdentities()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(Valid()).Build();
        var settings = CloudTenantSettings.FromConfiguration(config, _ => Connection)!;
        Assert.NotEqual(settings.TenantId, settings.CompanyId);
        Assert.Equal("TORITO", settings.Code);
        Assert.Equal(Connection, settings.ConnectionString);
    }

    [Theory]
    [InlineData("GET", "/api/manufacturer/companies")]
    [InlineData("POST", "/api/sales/123/fiscal-document")]
    [InlineData("POST", "/api/pos/returns/123/credit-note")]
    [InlineData("PUT", "/api/admin/arca/settings")]
    [InlineData("POST", "/api/sales/drafts/123/mercado-pago")]
    [InlineData("GET", "/clover/callback")]
    public void LabBoundaryBlocksProvisioningAndExternalIntegrations(string method, string path)
        => Assert.False(CloudTenantBoundary.AllowsLabRequest(method, path));

    [Theory]
    [InlineData("GET", "/api/health/ready")]
    [InlineData("POST", "/api/sessions")]
    [InlineData("GET", "/api/admin/products")]
    [InlineData("POST", "/api/sales/drafts")]
    public void LabBoundaryKeepsInternalBusinessFlowsAvailable(string method, string path)
        => Assert.True(CloudTenantBoundary.AllowsLabRequest(method, path));

    [Theory]
    [InlineData("/api/manufacturer/companies", false)]
    [InlineData("/api/central/v1/summary", false)]
    [InlineData("/api/sales/123/fiscal-document", true)]
    [InlineData("/api/admin/arca-settings", true)]
    [InlineData("/api/sales/123/mercado-pago", true)]
    public void AuthorizedIntegrationsKeepTenantProvisioningBlocked(string path, bool allowed)
        => Assert.Equal(allowed, CloudTenantBoundary.AllowsRequest("POST", path, integrationsEnabled: true));
}
