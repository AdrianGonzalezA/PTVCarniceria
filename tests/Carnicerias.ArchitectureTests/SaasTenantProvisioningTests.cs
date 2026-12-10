using Carnicerias.PlatformAccess;

namespace Carnicerias.ArchitectureTests;

public sealed class SaasTenantProvisioningTests
{
    [Fact]
    public void TenantResourceNamesDependOnlyOnServerIdentity()
    {
        var id = Guid.Parse("11111111-2222-3333-4444-555555555555");
        var names = SaasTenantResourceNames.For(id);
        Assert.Equal("carnicerias_t_11111111222233334444555555555555", names.Database);
        Assert.EndsWith("_owner", names.OwnerRole, StringComparison.Ordinal);
        Assert.EndsWith("_app", names.RuntimeRole, StringComparison.Ordinal);
        Assert.DoesNotContain('-', names.Database);
        Assert.Throws<ArgumentException>(() => SaasTenantResourceNames.For(Guid.Empty));
    }

    [Fact]
    public void CreationSpecificationNormalizesPublicIdentityWithoutContainingPlainPassword()
    {
        var specification = Specification(" piloto ");
        Assert.Equal("PILOTO", specification.Code);
        Assert.DoesNotContain("$argon2id$", specification.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain(specification.IssuerCuit, specification.ToString(), StringComparison.Ordinal);
        Assert.Equal("admin@example.test", specification.AdminEmail);
    }

    [Theory]
    [InlineData("OTHER/DB")]
    [InlineData("x;drop database postgres")]
    [InlineData("-EMPRESA")]
    [InlineData("EMPRESA-")]
    public void CreationRejectsNonCanonicalSqlOrPathInput(string code)
        => Assert.Throws<ArgumentException>(() => Specification(code));

    [Fact]
    public void RetryPreservesIdentityAndNeverRecreatesAnAlreadyReadyTenant()
    {
        Assert.True(SaasTenantProvisioningPolicy.CanRetry("failed"));
        Assert.False(SaasTenantProvisioningPolicy.CanRetry("ready"));
        Assert.False(SaasTenantProvisioningPolicy.CanRetry("provisioning"));
        Assert.False(SaasTenantProvisioningPolicy.CanRetry("pending"));
    }

    [Fact]
    public void UserIdentityNormalizationIsAppliedBeforeReservingResources()
    {
        Assert.Throws<ArgumentException>(() => new SaasTenantSpecification(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),
            "Empresa","PILOTO","20000000001","admin＠empresa","admin@example.test","$argon2id$test-hash",Guid.NewGuid()));
    }

    private static SaasTenantSpecification Specification(string code) => new(Guid.NewGuid(), Guid.NewGuid(),
        Guid.NewGuid(), "Empresa de prueba", code, "20000000001", "admin", "ADMIN@example.test",
        "$argon2id$test-hash", Guid.NewGuid());
}
