using Carnicerias.Api.Cloud;

namespace Carnicerias.Api.Payments;

/// <summary>Operator-configured public origin; never derived from forwarded/request headers.</summary>
public static class CloverTenantCallback
{
    public static string? PublicOrigin(string? configured)
    {
        if (configured is null || configured != configured.Trim() ||
            !Uri.TryCreate(configured, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps || uri.Port != 443 ||
            uri.HostNameType != UriHostNameType.Dns || !uri.Host.Contains('.') ||
            uri.AbsolutePath != "/" || uri.UserInfo.Length != 0 ||
            uri.Query.Length != 0 || uri.Fragment.Length != 0) return null;
        return uri.GetLeftPart(UriPartial.Authority);
    }

    public static string? Address(string? configured, string tenantCode)
    {
        var origin = PublicOrigin(configured);
        if (origin is null || !CloudTenantRoute.ValidCode(tenantCode))
            return null;
        return origin + "/tenants/" + tenantCode + "/clover/callback";
    }

    public static bool AllowsSaasRequest(bool explicitTenant, string? configured)
        => explicitTenant && PublicOrigin(configured) is not null;

    public static string? ForRequest(HttpContext context)
    {
        var cloud = context.RequestServices.GetService<CloudTenantRequestContext>();
        var configuration = context.RequestServices.GetRequiredService<IConfiguration>();
        if (cloud?.IsBound != true)
            return configuration.GetValue<bool>("CloudTenant:Enabled") ? null : CloverOAuthFlow.CallbackUrl;
        return Address(configuration["Clover:TenantPublicOrigin"], cloud.Tenant.Code);
    }
}
