using Carnicerias.Api.Cloud;
using Microsoft.AspNetCore.Http;

namespace Carnicerias.ArchitectureTests;

public sealed class CloudTenantRoutingTests
{
    [Theory]
    [InlineData("/tenants/TORITO/api/sessions", "TORITO", "/api/sessions")]
    [InlineData("/tenants/EMPRESA-2/api/catalog/products", "EMPRESA-2", "/api/catalog/products")]
    public void ExplicitRoutePreservesBusinessPath(string path, string code, string remaining)
    {
        var route = CloudTenantRoute.Parse(path);
        Assert.True(route.IsExplicit);
        Assert.True(route.IsValid);
        Assert.Equal(code, route.Code);
        Assert.Equal(remaining, route.RemainingPath);
        Assert.Equal("/tenants/" + code, route.PathBase);
    }

    [Theory]
    [InlineData("/tenants/torito/api/sessions")]
    [InlineData("/tenants/TORITO")]
    [InlineData("/tenants/TORITO/portal")]
    [InlineData("/tenants/TORITO%2fOTRA/api/sessions")]
    [InlineData("/tenants/-TORITO/api/sessions")]
    [InlineData("/tenants//api/sessions")]
    [InlineData("/TENANTS/TORITO/api/sessions")]
    public void InvalidExplicitRouteNeverBecomesDefault(string path)
    {
        var route = CloudTenantRoute.Parse(path);
        Assert.True(route.IsExplicit);
        Assert.False(route.IsValid);
    }

    [Fact]
    public void LegacyPathIsExplicitlyDistinguished()
    {
        var route = CloudTenantRoute.Parse("/api/sessions");
        Assert.False(route.IsExplicit);
        Assert.True(route.IsValid);
        Assert.Null(route.Code);
    }

    [Fact]
    public void CookiePathMatchesSelectedRoute()
    {
        Assert.Equal("/api", CloudTenantRoute.CookiePath(PathString.Empty));
        Assert.Equal("/tenants/TORITO/api", CloudTenantRoute.CookiePath(new PathString("/tenants/TORITO")));
    }

    [Fact]
    public void RequestContextFailsClosedUntilBound()
    {
        var context = new CloudTenantRequestContext();
        Assert.False(context.IsBound);
        Assert.Throws<InvalidOperationException>(() => context.Tenant);
    }
}
