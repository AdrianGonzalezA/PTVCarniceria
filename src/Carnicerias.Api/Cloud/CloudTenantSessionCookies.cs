using System.Security.Cryptography;
using Carnicerias.Api.Sessions;
using Microsoft.AspNetCore.DataProtection;

namespace Carnicerias.Api.Cloud;

public static class CloudTenantSessionCookies
{
    private const string Prefix = "v1.";
    public static string Protect(HttpContext context, string credential) => IsRouted(context)
        ? Prefix + Protector(context).Protect(credential) : credential;

    public static string? Read(HttpContext context)
    {
        var value = context.Request.Cookies[SessionEndpoints.CookieName];
        if (!IsRouted(context)) return value;
        if (value is null || value.Length > 2048 || !value.StartsWith(Prefix, StringComparison.Ordinal)) return null;
        try { return Protector(context).Unprotect(value[Prefix.Length..]); }
        catch (CryptographicException) { return null; }
    }

    private static bool IsRouted(HttpContext context) => context.Request.PathBase.StartsWithSegments("/tenants");
    private static IDataProtector Protector(HttpContext context) => context.RequestServices
        .GetRequiredService<IDataProtectionProvider>().CreateProtector("Carnicerias.Cloud.Session.v1");
}
