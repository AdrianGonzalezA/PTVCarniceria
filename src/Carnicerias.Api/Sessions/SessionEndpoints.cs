using Carnicerias.Api.Cloud;
using Carnicerias.Api.Organization;
using Carnicerias.Api.Contracts;
using Carnicerias.Api.Federation;
using Carnicerias.Api.Security;
using Carnicerias.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Carnicerias.Api.Sessions;

public static class SessionEndpoints
{
    public const string CookieName = "carnicerias.session";

    public static IEndpointRouteBuilder MapSessionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/sessions", CreateSessionAsync);
        endpoints.MapGet("/api/sessions/current", GetCurrentSessionAsync);
        endpoints.MapDelete("/api/sessions/current", DeleteCurrentSessionAsync);
        endpoints.MapGet("/api/operational-contexts", GetOperationalContextsAsync);
        endpoints.MapPut("/api/sessions/current/context", SelectOperationalContextAsync);
        return endpoints;
    }

    private static async Task<IResult> CreateSessionAsync(
        LoginRequest? request,
        SessionAuthenticationService sessions,
        PosTerminalAuthenticationService terminals,
        BranchServiceSettings branchBinding,
        PlatformAccessDbContext db,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        if (request is null ||
            string.IsNullOrWhiteSpace(request.Credential) ||
            string.IsNullOrWhiteSpace(request.Password) ||
            request.Credential.Length > 320 ||
            (request.CompanyCode?.Length ?? 0) > 40 ||
            System.Text.Encoding.UTF8.GetByteCount(request.Password) > 1024)
        {
            return Error(StatusCodes.Status400BadRequest, "VALIDATION_ERROR");
        }

        var origin = httpContext.Request.Headers.Origin.ToString();
        if (!string.IsNullOrEmpty(origin) && !RequestOriginValidator.IsAllowed(origin, httpContext.Request))
            return Error(StatusCodes.Status403Forbidden, "CSRF_REJECTED");

        var terminalCredentialPresent = httpContext.Request.Headers.ContainsKey(Pos.PosTerminalEndpoints.CredentialHeader);
        var terminal = terminalCredentialPresent
            ? await terminals.FindActiveAsync(
                httpContext.Request.Headers[Pos.PosTerminalEndpoints.CredentialHeader].ToString(), cancellationToken)
            : null;
        if (terminalCredentialPresent && terminal is null)
            return Error(StatusCodes.Status401Unauthorized, "POS_TERMINAL_REQUIRED");

        if (terminal is null && string.IsNullOrWhiteSpace(request.CompanyCode))
            return Error(StatusCodes.Status400BadRequest, "VALIDATION_ERROR");

        await using var terminalLifecycle = terminal is null ? null : await db.Database.BeginTransactionAsync(cancellationToken);
        if(terminal is not null)
        {
            await PosTerminalLifecycle.LockAsync(db,terminal.Id,cancellationToken);
            var currentTerminal=await terminals.FindActiveAsync(httpContext.Request.Headers[Pos.PosTerminalEndpoints.CredentialHeader].ToString(),cancellationToken);
            if(currentTerminal?.Id!=terminal.Id)return Error(401,"POS_TERMINAL_REQUIRED");
            terminal=currentTerminal;
        }
        var normalizedCompanyCode = request.CompanyCode?.Trim().ToUpperInvariant();
        var companyId = terminal?.CompanyId ?? await db.Companies
            .Where(company => company.Code == normalizedCompanyCode && company.IsActive)
            .Select(company => company.Id)
            .SingleOrDefaultAsync(cancellationToken);
        if (terminal is not null && normalizedCompanyCode is not null &&
            !await db.Companies.AnyAsync(company => company.Id == terminal.CompanyId &&
                                                company.Code == normalizedCompanyCode, cancellationToken))
            companyId = Guid.Empty;
        if (!BranchOperationalScope.AllowsCompany(branchBinding, companyId))
            companyId = Guid.Empty;

        var created = await sessions.CreateAsync(
            companyId, request.Credential, request.Password, terminal?.Id, cancellationToken);
        if (created is null)
        {
            return Error(StatusCodes.Status401Unauthorized, "AUTHENTICATION_FAILED");
        }

        if(terminalLifecycle is not null)await terminalLifecycle.CommitAsync(cancellationToken);
        httpContext.Response.Cookies.Append(CookieName, CloudTenantSessionCookies.Protect(httpContext, created.Credential), new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = CloudTenantRoute.CookiePath(httpContext.Request.PathBase),
            Expires = created.Session.ExpiresAtUtc
        });

        return Results.Ok(new SessionResponse(
            created.User.Id,
            created.User.Username,
            created.Session.ExpiresAtUtc,
            null,
            branchBinding.IsEnabled, await CompanyProfileEndpoints.BrandAsync(db,companyId,cancellationToken)));
    }

    private static async Task<IResult> GetCurrentSessionAsync(
        SessionAuthenticationService sessions,
        PosTerminalAuthenticationService terminals,
        OperationalContextAccessService contexts,
        BranchServiceSettings branchBinding,
        PlatformAccessDbContext db,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var credential = CloudTenantSessionCookies.Read(httpContext);
        var current = await sessions.FindActiveAsync(credential, cancellationToken);
        if (current is null || !(await TerminalSessionValidator.ValidateAsync(
                current.Session, httpContext, terminals, cancellationToken)).IsValid)
        {
            return Error(StatusCodes.Status401Unauthorized, "NOT_AUTHENTICATED");
        }

        if (current.Session.CompanyId is not Guid companyId ||
            !BranchOperationalScope.AllowsCompany(branchBinding, companyId) ||
            current.Session.BranchId is Guid branchId &&
            !BranchOperationalScope.AllowsContext(branchBinding, companyId, branchId))
            return Error(StatusCodes.Status401Unauthorized, "NOT_AUTHENTICATED");

        var context = await contexts.ResolveSessionAsync(current.Session, cancellationToken);
        return Results.Ok(new SessionResponse(
            current.User.Id,
            current.User.Username,
            current.Session.ExpiresAtUtc,
            ToResponse(context),
            branchBinding.IsEnabled, await CompanyProfileEndpoints.BrandAsync(db,companyId,cancellationToken)));
    }

    private static async Task<IResult> GetOperationalContextsAsync(
        SessionAuthenticationService sessions,
        PosTerminalAuthenticationService terminals,
        OperationalContextAccessService contexts,
        BranchServiceSettings branchBinding,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var current = await sessions.FindActiveAsync(
            CloudTenantSessionCookies.Read(httpContext),
            cancellationToken);
        if (current is null)
        {
            return Error(StatusCodes.Status401Unauthorized, "NOT_AUTHENTICATED");
        }

        var terminalCheck = await TerminalSessionValidator.ValidateAsync(
            current.Session, httpContext, terminals, cancellationToken);
        if (!terminalCheck.IsValid)
            return Error(StatusCodes.Status401Unauthorized, "NOT_AUTHENTICATED");

        if (current.Session.CompanyId is not Guid companyId ||
            !BranchOperationalScope.AllowsCompany(branchBinding, companyId))
            return Error(StatusCodes.Status401Unauthorized, "NOT_AUTHENTICATED");

        var options = BranchOperationalScope.Restrict(
            await contexts.ListAsync(current.User.Id, cancellationToken), branchBinding);
        if (terminalCheck.Terminal is { } terminal)
        {
            options = options
                .Where(company => company.CompanyId == terminal.CompanyId)
                .Select(company => company with
                {
                    Branches = company.Branches.Where(branch => branch.BranchId == terminal.BranchId).ToArray()
                })
                .Where(company => company.Branches.Count > 0)
                .ToArray();
        }
        return Results.Ok(options.Select(company => new OperationalCompanyResponse(
            company.CompanyId,
            company.CompanyName,
            company.Branches.Select(branch => new OperationalBranchResponse(branch.BranchId, branch.BranchName))
                .ToArray())));
    }

    private static async Task<IResult> SelectOperationalContextAsync(
        SelectOperationalContextRequest? request,
        SessionAuthenticationService sessions,
        PosTerminalAuthenticationService terminals,
        OperationalContextAccessService contexts,
        OperationalContextChangeGuard contextChangeGuard,
        BranchServiceSettings branchBinding,
        PlatformAccessDbContext db,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var origin = httpContext.Request.Headers.Origin.ToString();
        if (!string.IsNullOrEmpty(origin) && !RequestOriginValidator.IsAllowed(origin, httpContext.Request))
        {
            return Error(StatusCodes.Status403Forbidden, "CSRF_REJECTED");
        }

        if (request is null || request.CompanyId == Guid.Empty || request.BranchId == Guid.Empty)
        {
            return Error(StatusCodes.Status400BadRequest, "VALIDATION_ERROR");
        }

        var current = await sessions.FindActiveAsync(
            CloudTenantSessionCookies.Read(httpContext),
            cancellationToken);
        if (current is null)
        {
            return Error(StatusCodes.Status401Unauthorized, "NOT_AUTHENTICATED");
        }

        var terminalCheck = await TerminalSessionValidator.ValidateAsync(
            current.Session, httpContext, terminals, cancellationToken);
        if (!terminalCheck.IsValid)
            return Error(StatusCodes.Status401Unauthorized, "NOT_AUTHENTICATED");

        if (current.Session.CompanyId is not Guid sessionCompanyId ||
            !BranchOperationalScope.AllowsCompany(branchBinding, sessionCompanyId))
            return Error(StatusCodes.Status401Unauthorized, "NOT_AUTHENTICATED");

        if (!BranchOperationalScope.AllowsContext(branchBinding, request.CompanyId, request.BranchId))
            return Error(StatusCodes.Status403Forbidden, "BRANCH_INSTALLATION_MISMATCH");

        if (terminalCheck.Terminal is { } terminal)
        {
            if (terminal.CompanyId != request.CompanyId || terminal.BranchId != request.BranchId)
                return Error(StatusCodes.Status403Forbidden, "POS_TERMINAL_BRANCH_MISMATCH");
        }

        var requestedContext = await contexts.ResolveAsync(
            current.User.Id,
            current.Session.Id,
            request.CompanyId,
            request.BranchId,
            cancellationToken);
        if (requestedContext is null)
        {
            return Error(StatusCodes.Status403Forbidden, "CONTEXT_NOT_ASSIGNED");
        }

        var currentContext = await contexts.ResolveSessionAsync(current.Session, cancellationToken);
        if (currentContext is not null &&
            (currentContext.Context.CompanyId != request.CompanyId ||
             currentContext.Context.BranchId != request.BranchId))
        {
            var check = await contextChangeGuard.CheckAsync(currentContext.Context, cancellationToken);
            if (!check.IsAvailable)
            {
                return Error(StatusCodes.Status503ServiceUnavailable, "CONTEXT_BLOCK_CHECK_UNAVAILABLE");
            }

            if (check.Blocks.Count > 0)
            {
                return Error(
                    StatusCodes.Status409Conflict,
                    "CONTEXT_CHANGE_BLOCKED",
                    check.Blocks.Cast<object>().ToArray());
            }
        }

        var context = await contexts.SelectAsync(
            current.Session,
            request.CompanyId,
            request.BranchId,
            cancellationToken);
        if (context is null)
        {
            return Error(StatusCodes.Status403Forbidden, "CONTEXT_NOT_ASSIGNED");
        }

        return Results.Ok(new SessionResponse(
            current.User.Id,
            current.User.Username,
            current.Session.ExpiresAtUtc,
            ToResponse(context),
            branchBinding.IsEnabled, await CompanyProfileEndpoints.BrandAsync(db,request.CompanyId,cancellationToken)));
    }

    private static async Task<IResult> DeleteCurrentSessionAsync(
        SessionAuthenticationService sessions,
        PosTerminalAuthenticationService terminals,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var origin = httpContext.Request.Headers.Origin.ToString();
        if (!string.IsNullOrEmpty(origin) && !RequestOriginValidator.IsAllowed(origin, httpContext.Request))
        {
            return Error(StatusCodes.Status403Forbidden, "CSRF_REJECTED");
        }

        var current = await sessions.FindActiveAsync(CloudTenantSessionCookies.Read(httpContext), cancellationToken);
        if (current is null || !(await TerminalSessionValidator.ValidateAsync(
                current.Session, httpContext, terminals, cancellationToken)).IsValid)
            return Error(StatusCodes.Status401Unauthorized, "NOT_AUTHENTICATED");

        await sessions.RevokeAsync(CloudTenantSessionCookies.Read(httpContext), cancellationToken);
        httpContext.Response.Cookies.Delete(CookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = CloudTenantRoute.CookiePath(httpContext.Request.PathBase)
        });
        return Results.NoContent();
    }

    private static OperationalContextResponse? ToResponse(AuthorizedOperationalContext? context) => context is null
        ? null
        : new OperationalContextResponse(
            context.Context.UserId,
            context.Context.CompanyId,
            context.CompanyName,
            context.Context.BranchId,
            context.BranchName,
            context.Context.Permissions.Order(StringComparer.Ordinal).ToArray(),
            context.Context.SessionId);

    private static IResult Error(int statusCode, string code, IReadOnlyList<object>? details = null) => Results.Json(
        new ErrorResponse(new ApiError(code, "No se pudo completar la solicitud", details ?? [])),
        statusCode: statusCode);

    private sealed record LoginRequest(string? CompanyCode, string? Credential, string? Password);

    private sealed record SelectOperationalContextRequest(Guid CompanyId, Guid BranchId);
}
