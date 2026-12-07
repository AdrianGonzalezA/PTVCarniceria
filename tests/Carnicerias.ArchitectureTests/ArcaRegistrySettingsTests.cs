using Carnicerias.Infrastructure;
namespace Carnicerias.ArchitectureTests;

public sealed class ArcaRegistrySettingsTests
{
    [Fact] public void SeparateRegistryProfileHasNoInvoicePointOfSaleAndRequiresCertificateToEnable() { var now = DateTimeOffset.UtcNow; var user = Guid.NewGuid(); var r = new ArcaRegistrySettings(Guid.NewGuid()); Assert.Throws<InvalidOperationException>(() => r.Update("20164755100", true, user, now)); r.Update("20164755100", false, user, now); r.AssignCertificate([1, 2, 3], null, "CN=Consulta", new string('A', 40), now.AddDays(-1), now.AddDays(30), user, now); r.Update("20164755100", true, user, now); Assert.True(r.Enabled); Assert.Equal("20164755100", r.RepresentedCuit); Assert.Equal(new byte[] { 1, 2, 3 }, r.ProtectedPfx); r.Update("20164755100", false, user, now); Assert.False(r.Enabled); Assert.NotNull(r.ProtectedPfx); }
    [Fact] public void InvalidIdentificationOrExpiredCertificateCannotEnableProductionLookup() { var now = DateTimeOffset.UtcNow; var user = Guid.NewGuid(); var r = new ArcaRegistrySettings(Guid.NewGuid()); Assert.Throws<ArgumentException>(() => r.Update("20164755101", false, user, now)); r.AssignCertificate([1], null, "CN=Caducado", new string('B', 40), now.AddDays(-5), now.AddDays(-1), user, now); Assert.Throws<InvalidOperationException>(() => r.Update("20164755100", true, user, now)); Assert.False(r.Enabled); }
}
