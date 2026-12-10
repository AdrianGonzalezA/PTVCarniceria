using Carnicerias.Api.Cloud;
using Carnicerias.Api.Contracts;
using Carnicerias.Api.Federation;
using Carnicerias.Api.Sessions;
using Carnicerias.Infrastructure;
using Carnicerias.PlatformAccess;

namespace Carnicerias.Api.Security;

public sealed class OperationalAuthorizationFilter(string? requiredPermission) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        var services = httpContext.RequestServices;
        var sessions = services.GetRequiredService<SessionAuthenticationService>();
        var contexts = services.GetRequiredService<OperationalContextAccessService>();
        var terminals = services.GetRequiredService<PosTerminalAuthenticationService>();
        var accessor = services.GetRequiredService<OperationalContextAccessor>();
        var branchBinding = services.GetRequiredService<BranchServiceSettings>();
        var current = await sessions.FindActiveAsync(
            CloudTenantSessionCookies.Read(httpContext),
            httpContext.RequestAborted);

        if (current is null)
        {
            return Error(StatusCodes.Status401Unauthorized, "NOT_AUTHENTICATED");
        }

        var terminalCheck = await TerminalSessionValidator.ValidateAsync(
            current.Session, httpContext, terminals, httpContext.RequestAborted);
        if (!terminalCheck.IsValid)
            return Error(StatusCodes.Status401Unauthorized, "POS_TERMINAL_REQUIRED");

        if (current.Session.CompanyId is not Guid companyId ||
            current.Session.BranchId is not Guid branchId ||
            !BranchOperationalScope.AllowsContext(branchBinding, companyId, branchId))
            return Error(StatusCodes.Status403Forbidden, "OPERATIONAL_CONTEXT_REQUIRED");

        var authorized = await contexts.ResolveSessionAsync(current.Session, httpContext.RequestAborted);
        if (authorized is null)
        {
            return Error(StatusCodes.Status403Forbidden, "OPERATIONAL_CONTEXT_REQUIRED");
        }

        if (authorized.Context.Roles is { } roleCodes &&
            roleCodes.Contains("production") &&
            !roleCodes.Contains("administrator") &&
            !roleCodes.Contains("cashier") &&
            !httpContext.Request.Path.StartsWithSegments("/api/production"))
        {
            return Error(StatusCodes.Status403Forbidden, "PRODUCTION_ONLY");
        }

        if (requiredPermission is not null && !authorized.Context.Permissions.Contains(requiredPermission))
        {
            return Error(StatusCodes.Status403Forbidden, "PERMISSION_REQUIRED");
        }

        accessor.Set(authorized.Context, terminalCheck.Terminal?.Id);
        return await next(context);
    }

    private static IResult Error(int statusCode, string code) => Results.Json(
        new ErrorResponse(new ApiError(code, "No se pudo completar la solicitud", [])),
        statusCode: statusCode);
}
