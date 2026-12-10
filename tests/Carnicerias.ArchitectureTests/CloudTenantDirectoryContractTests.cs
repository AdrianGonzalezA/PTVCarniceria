using System.Text.Json;
using Carnicerias.Api.Cloud;
using Carnicerias.PlatformAccess;
using Microsoft.Extensions.Configuration;

namespace Carnicerias.ArchitectureTests;

public sealed class CloudTenantDirectoryContractTests
{
    [Fact]
    public void PublicTenantIdentityDoesNotRevealInfrastructureOrFiscalCredentials()
    {
        var registration = new TenantDirectoryRegistration(Guid.NewGuid(), Guid.NewGuid(), "TORITO",
            "Carnicerías Torito", "30710106513", "torito-runtime-connection", "torito-data-protection",
            "20261207202940_AddSaleReturnSettlement");
        var now = DateTimeOffset.UtcNow;
        var entry = new TenantDirectoryEntry(registration, TenantDirectoryStatus.Ready, 3, now, now);
        var response = CloudTenantDirectoryResponse.FromEntry(entry, true);
        var json = JsonSerializer.Serialize(response, JsonSerializerOptions.Web);
        Assert.Equal(registration.TenantId, response.TenantId);
        Assert.Equal("TORITO", response.Code);
        Assert.Equal("ready", response.Status);
        Assert.Equal(3, response.Revision);
        Assert.DoesNotContain(registration.ConnectionSecretReference, json, StringComparison.Ordinal);
        Assert.DoesNotContain(registration.DataProtectionKeyReference, json, StringComparison.Ordinal);
        Assert.DoesNotContain(registration.IssuerCuit, json, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DirectoryGateIsAnExplicitOptIn(bool enabled)
    {
        var values = new Dictionary<string, string?>
        {
            ["CloudTenant:Enabled"] = "true",
            ["CloudTenant:DirectoryEnabled"] = enabled.ToString(),
            ["CloudTenant:TenantId"] = Guid.NewGuid().ToString(),
            ["CloudTenant:CompanyId"] = Guid.NewGuid().ToString(),
            ["CloudTenant:Code"] = "TORITO",
            ["CloudTenant:ConnectionStringFile"] = Path.GetFullPath("fake-connection"),
            ["CloudTenant:DataProtectionKeysPath"] = Path.GetFullPath("fake-keys")
        };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        var settings = CloudTenantSettings.FromConfiguration(configuration,
            _ => "Host=db;Database=carnicerias_saas_dev;Username=carnicerias_saas_app;Password=fake")!;
        Assert.Equal(enabled, settings.DirectoryEnabled);
        Assert.Equal("torito-runtime-connection", settings.ConnectionSecretReference);
        Assert.Equal("torito-data-protection", settings.DataProtectionKeyReference);
    }

    [Fact]
    public void DiagnosticResponseShowsEffectiveUnavailableState()
    {
        var registration = new TenantDirectoryRegistration(Guid.NewGuid(), Guid.NewGuid(), "TORITO",
            "Torito", "30710106513", "torito-runtime-connection", "torito-data-protection",
            "20261207202940_AddSaleReturnSettlement");
        var now = DateTimeOffset.UtcNow;
        var entry = new TenantDirectoryEntry(registration, TenantDirectoryStatus.Ready, 1, now, now);
        Assert.Equal("unavailable", CloudTenantDirectoryResponse.FromEntry(entry, false).Status);
    }

    [Theory]
    [InlineData("/api/sales", true)]
    [InlineData("/clover/launch", true)]
    [InlineData("/clover/callback", true)]
    [InlineData("/api/health/ready", false)]
    [InlineData("/api/admin/cloud-tenant", false)]
    [InlineData("/styles.css", false)]
    public void StatefulPublicCallbacksRespectDirectoryGate(string path, bool expected)
        => Assert.Equal(expected, CloudTenantDirectoryBoundary.RequiresCheck(path));
}
