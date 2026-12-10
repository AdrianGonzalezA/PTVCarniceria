using Carnicerias.Api.Cloud;
using Carnicerias.Api.Sessions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Carnicerias.ArchitectureTests;

public sealed class CloudTenantSessionTests
{
    [Fact]
    public void RoutedCookieCannotBeReplayedForAnotherTenant()
    {
        var first = Context("/tenants/TORITO", new EphemeralDataProtectionProvider());
        var second = Context("/tenants/OTRA", new EphemeralDataProtectionProvider());
        var protectedCookie = CloudTenantSessionCookies.Protect(first, "test-session-credential");
        first.Request.Headers.Cookie = SessionEndpoints.CookieName + "=" + protectedCookie;
        second.Request.Headers.Cookie = SessionEndpoints.CookieName + "=" + protectedCookie;
        Assert.Equal("test-session-credential", CloudTenantSessionCookies.Read(first));
        Assert.Null(CloudTenantSessionCookies.Read(second));
    }

    [Fact]
    public void ExplicitRouteRejectsLegacyOrTamperedCookie()
    {
        var context = Context("/tenants/TORITO", new EphemeralDataProtectionProvider());
        context.Request.Headers.Cookie = SessionEndpoints.CookieName + "=raw-legacy-token";
        Assert.Null(CloudTenantSessionCookies.Read(context));
        context.Request.Headers.Cookie = SessionEndpoints.CookieName + "=v1.invalid";
        Assert.Null(CloudTenantSessionCookies.Read(context));
    }

    [Fact]
    public void ExistingRootCookieRemainsCompatible()
    {
        var context = Context("", new EphemeralDataProtectionProvider());
        context.Request.Headers.Cookie = SessionEndpoints.CookieName + "=legacy-token";
        Assert.Equal("legacy-token", CloudTenantSessionCookies.Read(context));
        Assert.Equal("legacy-token", CloudTenantSessionCookies.Protect(context, "legacy-token"));
    }

    private static DefaultHttpContext Context(string pathBase, IDataProtectionProvider provider)
    {
        var services = new ServiceCollection().AddSingleton(provider).BuildServiceProvider();
        return new DefaultHttpContext { RequestServices = services, Request = { PathBase = pathBase } };
    }
}
