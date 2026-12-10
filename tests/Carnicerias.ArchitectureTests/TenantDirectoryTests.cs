using Carnicerias.PlatformAccess;

namespace Carnicerias.ArchitectureTests;

public sealed class TenantDirectoryTests
{
    private static readonly Guid Tenant = Guid.Parse("589f25cd-2c96-478c-b8c3-8a2262e4d806");
    private static readonly Guid CompanyId = Guid.Parse("b358aa02-f803-47c7-a9e3-8527d5451a98");
    private static TenantDirectoryRegistration Registration(string code = "TORITO", string name = "Carnicerías Torito",
        string cuit = "30710106513", string connection = "torito-runtime-connection",
        string keys = "torito-data-protection", string schema = "20261207202940_AddSaleReturnSettlement")
        => new(Tenant, CompanyId, code, name, cuit, connection, keys, schema);

    [Fact]
    public void RegistrationKeepsDistinctIdentitiesAndLogicalReferences()
    {
        var value = Registration();
        Assert.Equal(Tenant, value.TenantId);
        Assert.Equal(CompanyId, value.CompanyId);
        Assert.Equal("torito-runtime-connection", value.ConnectionSecretReference);
        Assert.DoesNotContain("30710106513", value.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("../torito")]
    [InlineData("Host=db;Password=fake")]
    [InlineData("/run/secrets/connection")]
    [InlineData("C:\\secret")]
    public void InfrastructurePathsAndValuesCannotBeSecretReferences(string reference)
        => Assert.Throws<ArgumentException>(() => Registration(connection: reference));

    [Theory]
    [InlineData("")]
    [InlineData("torito")]
    [InlineData("-TORITO")]
    [InlineData("TORITO-")]
    [InlineData("TORITO OTRO")]
    public void DirectoryRequiresCanonicalCompanyCode(string code)
        => Assert.Throws<ArgumentException>(() => Registration(code: code));

    [Fact]
    public void InvalidIdentityAndMetadataAreRejected()
    {
        Assert.Throws<ArgumentException>(() => new TenantDirectoryRegistration(Guid.Empty, CompanyId,
            "TORITO", "Torito", "30710106513", "db-ref", "key-ref", "20261207202940_Migration"));
        Assert.Throws<ArgumentException>(() => Registration(cuit: "not-a-cuit"));
        Assert.Throws<ArgumentException>(() => Registration(name: ""));
        Assert.Throws<ArgumentException>(() => Registration(schema: "unknown"));
    }

    [Fact]
    public void OnlyReadyMatchingInstallationPassesBinding()
    {
        var now = DateTimeOffset.UtcNow;
        var entry = new TenantDirectoryEntry(Registration(), TenantDirectoryStatus.Ready, 1, now, now);
        Assert.True(TenantDirectoryBinding.Matches(entry, Tenant, CompanyId, "TORITO",
            "torito-runtime-connection", "torito-data-protection"));
        Assert.False(TenantDirectoryBinding.Matches(entry, Guid.NewGuid(), CompanyId, "TORITO",
            "torito-runtime-connection", "torito-data-protection"));
        Assert.False(TenantDirectoryBinding.Matches(entry, Tenant, Guid.NewGuid(), "TORITO",
            "torito-runtime-connection", "torito-data-protection"));
        Assert.False(TenantDirectoryBinding.Matches(entry, Tenant, CompanyId, "OTRO",
            "torito-runtime-connection", "torito-data-protection"));
        Assert.False(TenantDirectoryBinding.Matches(entry, Tenant, CompanyId, "TORITO",
            "other-db", "torito-data-protection"));
        Assert.False(TenantDirectoryBinding.Matches(entry, Tenant, CompanyId, "TORITO",
            "torito-runtime-connection", "other-keys"));
        var unavailable = new TenantDirectoryEntry(Registration(), TenantDirectoryStatus.Unavailable, 2, now, now);
        Assert.False(TenantDirectoryBinding.Matches(unavailable, Tenant, CompanyId, "TORITO",
            "torito-runtime-connection", "torito-data-protection"));
    }

    [Fact]
    public void InvalidRevisionAndTimelineCannotBeRestored()
    {
        var now = DateTimeOffset.UtcNow;
        Assert.Throws<ArgumentOutOfRangeException>(() => new TenantDirectoryEntry(Registration(),
            TenantDirectoryStatus.Ready, 0, now, now));
        Assert.Throws<ArgumentException>(() => new TenantDirectoryEntry(Registration(),
            TenantDirectoryStatus.Ready, 1, now, now.AddSeconds(-1)));
    }

    [Fact]
    public void IdenticalRegistrationDoesNotChangeRevisionOrDates()
    {
        var now = DateTimeOffset.UtcNow;
        var entry = new TenantDirectoryEntry(Registration(), TenantDirectoryStatus.Ready, 7, now, now);
        Assert.Same(entry, entry.UpdateVerifiedMetadata(Registration(), now.AddMinutes(1)));
    }

    [Fact]
    public void VerifiedMetadataUpdatePreservesIdentityAndAvailability()
    {
        var now = DateTimeOffset.UtcNow;
        var entry = new TenantDirectoryEntry(Registration(), TenantDirectoryStatus.Unavailable, 7, now, now);
        var updated = entry.UpdateVerifiedMetadata(Registration(name: "Torito actualizado"), now.AddMinutes(1));
        Assert.Equal(8, updated.Revision);
        Assert.Equal(now, updated.CreatedAtUtc);
        Assert.Equal(TenantDirectoryStatus.Unavailable, updated.Status);
        Assert.Equal("Torito actualizado", updated.Registration.DisplayName);
    }

    [Fact]
    public void RepeatedRegistrationCannotReplaceIdentityOrResources()
    {
        var now = DateTimeOffset.UtcNow;
        var entry = new TenantDirectoryEntry(Registration(), TenantDirectoryStatus.Ready, 1, now, now);
        Assert.Throws<InvalidOperationException>(() => entry.UpdateVerifiedMetadata(Registration(code: "OTRO"), now));
        Assert.Throws<InvalidOperationException>(() => entry.UpdateVerifiedMetadata(Registration(cuit: "20123456786"), now));
        Assert.Throws<InvalidOperationException>(() => entry.UpdateVerifiedMetadata(Registration(connection: "other-db"), now));
        Assert.Throws<InvalidOperationException>(() => entry.UpdateVerifiedMetadata(Registration(keys: "other-keys"), now));
    }

    [Fact]
    public void AppliedSchemaAndFiscalIdentityMustMatchVerifiedRegistration()
    {
        var now = DateTimeOffset.UtcNow;
        var entry = new TenantDirectoryEntry(Registration(), TenantDirectoryStatus.Ready, 1, now, now);
        var snapshot = new TenantDirectorySnapshot(entry, entry.Registration.SchemaVersion,
            entry.Registration.IssuerCuit, true, true);
        bool Allowed(TenantDirectorySnapshot value) => TenantDirectoryBinding.MatchesInstallation(value,
            Tenant, CompanyId, "TORITO", "torito-runtime-connection", "torito-data-protection",
            entry.Registration.SchemaVersion);
        Assert.True(Allowed(snapshot));
        Assert.False(Allowed(snapshot with { AppliedSchemaVersion = "20200101000000_Older" }));
        Assert.False(Allowed(snapshot with { CurrentIssuerCuit = "20123456786" }));
        Assert.False(Allowed(snapshot with { CompanyIsActive = false }));
        Assert.False(Allowed(snapshot with { InstallationMatches = false }));
    }

    [Fact]
    public void FiscalEditCannotChangeTenantCuit()
    {
        var now = DateTimeOffset.UtcNow;
        var entry = new TenantDirectoryEntry(Registration(), TenantDirectoryStatus.Ready, 1, now, now);
        Assert.True(TenantDirectoryBinding.AllowsFiscalIdentity(entry, CompanyId, "30710106513"));
        Assert.False(TenantDirectoryBinding.AllowsFiscalIdentity(entry, CompanyId, "20123456786"));
        Assert.False(TenantDirectoryBinding.AllowsFiscalIdentity(entry, Guid.NewGuid(), "30710106513"));
    }
}
