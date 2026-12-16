using Carnicerias.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Carnicerias.ArchitectureTests;
public sealed class CloverRegisterSettingsTests
{
    private static readonly string[] DeviceKey = ["MerchantId", "DeviceId"];
    private static readonly string[] RegisterKey = ["CompanyId", "BranchId", "PosTerminalId"];
    private const string App = "M4M8RHAJWQ3H2";
    private const string Merchant = "PBZBS7GECFJS1";
    private const string Raid = "HWCMN9R9PCEJG.M4M8RHAJWQ3H2";
    [Theory]
    [InlineData("HWCMN9R9PCEJG.PBZBS7GECFJS1", "device")]
    [InlineData("https://clover.com", "device")]
    [InlineData(Raid, "../other")]
    [InlineData(Raid, "")]
    public void RejectsMismatchedRaidAndInvalidDevice(string raid, string device) =>
        Assert.False(CloverRegisterSettings.ValidBinding(App, Merchant, raid, device));
    [Fact]
    public void BindingDoesNotMatchAnotherCompanyOrChangedMerchant()
    {
        var company = Guid.NewGuid(); var actor = Guid.NewGuid(); var now = DateTimeOffset.UtcNow;
        var mapping = new CloverRegisterSettings(company, Guid.NewGuid(), Guid.NewGuid(), App, Merchant, Raid, "device", actor, now);
        var gateway = new CloverGatewaySettings(company, App, Merchant, actor, now);
        Assert.True(mapping.Matches(gateway));
        Assert.False(mapping.Matches(new CloverGatewaySettings(Guid.NewGuid(), App, Merchant, actor, now)));
        gateway.UpdateIdentity(App, "AAAAAAAAAAAAA", actor, now);
        Assert.False(mapping.Matches(gateway));
    }
    [Fact]
    public void DatabaseModelEnforcesPhysicalDeviceUniquenessAndCompanyBranchRegister()
    {
        using var db = new PlatformAccessDbContext(new DbContextOptionsBuilder<PlatformAccessDbContext>()
            .UseNpgsql("Host=localhost;Database=unused_model_only").Options);
        var model = db.Model.FindEntityType(typeof(CloverRegisterSettings))!;
        Assert.Contains(model.GetIndexes(), i => i.IsUnique && i.Properties.Select(p => p.Name)
            .SequenceEqual(DeviceKey));
        Assert.Contains(model.GetForeignKeys(), fk => fk.PrincipalEntityType.ClrType == typeof(PosTerminal) &&
            fk.Properties.Select(p => p.Name).SequenceEqual(RegisterKey));
        Assert.True(model.FindProperty("UpdatedAtUtc")!.IsConcurrencyToken);
    }
}
