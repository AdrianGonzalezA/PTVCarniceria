using Carnicerias.Api.Payments;
using System.Data.Common;
using Carnicerias.Api.Contracts;

namespace Carnicerias.Api.Cloud;

public static class CloudTenantRoutingMiddleware
{
    public static void UseCloudTenantRouting(this IApplicationBuilder app, CloudTenantSettings defaultTenant)
    {
        app.Use(async (context, next) =>
        {
            if (!context.Request.PathBase.HasValue && context.Request.Path.StartsWithSegments("/api/health"))
            { await next(context); return; }
            var route = CloudTenantRoute.Parse(context.Request.Path.Value ?? "/");
            if (!route.IsValid) { await Reject(context, 404, "TENANT_NOT_FOUND"); return; }
            var originalPath = context.Request.Path;
            var originalBase = context.Request.PathBase;
            if (route.IsExplicit)
            {
                context.Request.PathBase = originalBase.Add(route.PathBase);
                context.Request.Path = route.RemainingPath;
            }
            try
            {
                if (!context.Request.Path.StartsWithSegments("/api") && !context.Request.Path.StartsWithSegments("/clover"))
                { await next(context); return; }
                CloudTenantSettings? tenant;
                try
                {
                    tenant = await context.RequestServices.GetRequiredService<ICloudTenantResolver>()
                        .ResolveAsync(route.Code ?? defaultTenant.Code, context.RequestAborted);
                }
                catch (Exception error) when (error is DbException or InvalidOperationException or IOException or UnauthorizedAccessException or ArgumentException)
                { await Reject(context, 503, "TENANT_UNAVAILABLE"); return; }
                if (tenant is null) { await Reject(context, 404, "TENANT_NOT_FOUND"); return; }
                context.RequestServices.GetRequiredService<CloudTenantRequestContext>().Bind(tenant);
                // Keep the global alias closed: callbacks must identify a tenant in a canonical path.
                if (context.Request.Path.Value?.Contains("clover", StringComparison.OrdinalIgnoreCase) == true &&
                    !CloverTenantCallback.AllowsSaasRequest(route.IsExplicit,
                        context.RequestServices.GetRequiredService<IConfiguration>()["Clover:TenantPublicOrigin"]))
                { await Reject(context, 403, "TENANT_CALLBACK_NOT_CONFIGURED"); return; }
                await next(context);
            }
            finally { context.Request.Path = originalPath; context.Request.PathBase = originalBase; }
        });
    }

    private static Task Reject(HttpContext context, int status, string code)
    {
        context.Response.StatusCode = status;
        context.Response.Headers.CacheControl = "no-store";
        return context.Response.WriteAsJsonAsync(new ErrorResponse(new ApiError(code,
            "No se pudo acceder a la empresa solicitada.", [])), context.RequestAborted);
    }
}
