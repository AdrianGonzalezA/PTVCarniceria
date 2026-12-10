using Carnicerias.Api.Contracts;
using Carnicerias.Api.Security;
using Carnicerias.Infrastructure;
using Carnicerias.PlatformAccess;

namespace Carnicerias.Api.Cloud;

public sealed record CloudTenantDirectoryResponse(Guid TenantId, Guid CompanyId, string Code, string Name,
    string Status, string SchemaVersion, long Revision)
{
    public static CloudTenantDirectoryResponse FromEntry(TenantDirectoryEntry entry, bool isAvailable)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return new(entry.Registration.TenantId, entry.Registration.CompanyId, entry.Registration.Code,
            entry.Registration.DisplayName, isAvailable && entry.Status == TenantDirectoryStatus.Ready ? "ready" : "unavailable",
            entry.Registration.SchemaVersion, entry.Revision);
    }
}

public static class CloudTenantDirectoryEndpoints
{
    public static void UseCloudTenantDirectory(this WebApplication app, CloudTenantSettings? settings, bool routed = false)
    {
        if (settings is not { DirectoryEnabled: true }) return;
        app.Use(async (context, next) =>
        {
            if (CloudTenantDirectoryBoundary.RequiresCheck(context.Request.Path.Value ?? "/"))
            {
                var directory = context.RequestServices.GetRequiredService<CloudTenantDirectoryAccess>();
                var selected = routed ? context.RequestServices.GetRequiredService<CloudTenantRequestContext>().Tenant : settings;
                if (await directory.FindReadyAsync(selected, context.RequestAborted) is null)
                {
                    context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                    context.Response.Headers.CacheControl = "no-store";
                    await context.Response.WriteAsJsonAsync(Error("TENANT_UNAVAILABLE",
                        "La empresa no está disponible. Reintentá más tarde."), context.RequestAborted);
                    return;
                }
            }
            await next(context);
        });
    }

    public static IEndpointRouteBuilder MapCloudTenantDirectoryEndpoints(this IEndpointRouteBuilder endpoints,
        CloudTenantSettings? settings, bool routed = false)
    {
        if (settings is not { DirectoryEnabled: true }) return endpoints;
        endpoints.MapGet("/api/admin/cloud-tenant", async (CloudTenantDirectoryAccess directory,
            OperationalContextAccessor accessor, HttpContext context, CancellationToken cancellationToken) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var selected = routed ? context.RequestServices.GetRequiredService<CloudTenantRequestContext>().Tenant : settings;
            if (accessor.Context.CompanyId != selected.CompanyId)
                return Results.Json(Error("TENANT_NOT_FOUND", "No se encontró la empresa."), statusCode: 404);
            var check = await directory.CheckAsync(selected, cancellationToken);
            if (check.Entry is null)
                return Results.Json(Error("TENANT_UNAVAILABLE", "La empresa no está disponible."), statusCode: 503);
            return Results.Ok(CloudTenantDirectoryResponse.FromEntry(check.Entry, check.IsAvailable));
        }).RequireOperationalPermission(PlatformPermissionCatalog.OrganizationManage);
        return endpoints;
    }

    private static ErrorResponse Error(string code, string message) => new(new ApiError(code, message, []));
}
