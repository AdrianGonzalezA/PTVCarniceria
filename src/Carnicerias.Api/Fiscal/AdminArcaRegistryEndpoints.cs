using Carnicerias.Api.Customers;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Carnicerias.Api.Security;
using Carnicerias.Infrastructure;
using Carnicerias.PlatformAccess;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using Npgsql;
namespace Carnicerias.Api.Fiscal;

public static class AdminArcaRegistryEndpoints
{
    private const int MaxBodyBytes = 1_500_000;
    public static IEndpointRouteBuilder MapAdminArcaRegistryEndpoints(this IEndpointRouteBuilder app)
    {
        var routes = app.MapGroup("/api/admin/arca-registry-settings").RequireOperationalPermission(PlatformPermissionCatalog.OrganizationManage);
        routes.MapGet("", GetAsync); routes.MapPut("", SaveAsync); routes.MapPost("/probe", ProbeAsync); return app;
    }
    private static async Task<IResult> GetAsync(PlatformAccessDbContext db, OperationalContextAccessor accessor,
        ArcaRegistrySettingsResolver resolver, TimeProvider time, HttpContext http, CancellationToken ct)
    {
        http.Response.Headers.CacheControl = "no-store";
        var saved = await db.ArcaRegistrySettings.AsNoTracking().SingleOrDefaultAsync(s => s.CompanyId == accessor.Context.CompanyId, ct);
        return Results.Ok(Response(saved, accessor.Context.CompanyId, resolver, time.GetUtcNow()));
    }
    private static async Task<IResult> SaveAsync(HttpRequest request, PlatformAccessDbContext db, OperationalContextAccessor accessor,
        ArcaRegistrySettingsResolver resolver, TimeProvider time, CancellationToken ct)
    {
        request.HttpContext.Response.Headers.CacheControl = "no-store";
        if (!AllowedOrigin(request.HttpContext)) return Error(403, "CSRF_REJECTED");
        if (request.ContentLength > MaxBodyBytes) return Error(413, "PFX_TOO_LARGE");
        var feature = request.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>(); if (feature is { IsReadOnly: false }) feature.MaxRequestBodySize = MaxBodyBytes;
        SaveRequest? body;
        try { body = await request.ReadFromJsonAsync<SaveRequest>(cancellationToken: ct); }
        catch (Exception e) when (e is JsonException or BadHttpRequestException) { return Error(400, "PFX_INVALID"); }
        if (body is null || body.Password?.Length > 1024 || !FiscalCuit.IsValid(body.RepresentedCuit)) return Error(400, "VALIDATION_ERROR");
        if (body.ContentBase64?.Length > 1_398_104) return Error(413, "PFX_TOO_LARGE");
        if (body.ContentBase64 is null && body.Password is not null) return Error(400, "PFX_INVALID");
        byte[]? pfx = null; byte[]? password = null;
        try
        {
            ArcaCertificateDetails? certificate = null;
            if (body.ContentBase64 is not null) { pfx = Convert.FromBase64String(body.ContentBase64); certificate = ArcaCertificateInspector.Inspect(pfx, body.Password, time.GetUtcNow()); }
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var saved = await db.ArcaRegistrySettings.SingleOrDefaultAsync(s => s.CompanyId == accessor.Context.CompanyId, ct);
            if (saved?.UpdatedAtUtc != body.ExpectedUpdatedAtUtc) return Error(409, "REGISTRY_SETTINGS_CHANGED");
            var isNew = saved is null; saved ??= new ArcaRegistrySettings(accessor.Context.CompanyId);
            var now = time.GetUtcNow();
            if (certificate is not null)
            {
                password = string.IsNullOrEmpty(body.Password) ? null : Encoding.UTF8.GetBytes(body.Password);
                saved.AssignCertificate(resolver.Protect(pfx!), password is null ? null : resolver.Protect(password), certificate.Subject,
                    certificate.Thumbprint, certificate.NotBeforeUtc, certificate.NotAfterUtc, accessor.Context.UserId, now);
            }
            saved.Update(body.RepresentedCuit, body.Enabled, accessor.Context.UserId, now);
            if (body.Enabled) { using var runtime = resolver.CreateRuntime(saved); using var loaded = runtime.LoadCertificate(); if (!loaded.HasPrivateKey || now < loaded.NotBefore || now >= loaded.NotAfter) return Error(400, "REGISTRY_CERTIFICATE_REQUIRED"); }
            if (isNew) db.ArcaRegistrySettings.Add(saved);
            await db.SaveChangesAsync(ct); await transaction.CommitAsync(ct);
            return Results.Ok(Response(saved, accessor.Context.CompanyId, resolver, now));
        }
        catch (Exception e) when (e is FormatException or CryptographicException) { return Error(400, "PFX_INVALID"); }
        catch (ArgumentException) { return Error(400, "VALIDATION_ERROR"); }
        catch (ArcaRegistryConfigurationException) { return Error(400, "REGISTRY_CERTIFICATE_REQUIRED"); }
        catch (InvalidOperationException e) when (e.Message == "REGISTRY_CERTIFICATE_REQUIRED") { return Error(400, "REGISTRY_CERTIFICATE_REQUIRED"); }
        catch (DbUpdateConcurrencyException) { return Error(409, "REGISTRY_SETTINGS_CHANGED"); }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: "23505" or "40001" or "40P01" }) { return Error(409, "REGISTRY_SETTINGS_CHANGED"); }
        catch (PostgresException e) when (e.SqlState is "40001" or "40P01") { return Error(409, "REGISTRY_SETTINGS_CHANGED"); }
        finally { if (pfx is not null) CryptographicOperations.ZeroMemory(pfx); if (password is not null) CryptographicOperations.ZeroMemory(password); }
    }
    private static async Task<IResult> ProbeAsync(ProbeRequest body, ArcaRegistryAccess access,
        OperationalContextAccessor accessor, HttpContext http, CancellationToken ct)
    {
        http.Response.Headers.CacheControl = "no-store";
        if (!AllowedOrigin(http)) return Error(403, "CSRF_REJECTED");
        if (!FiscalCuit.IsValid(body.Cuit)) return Error(400, "VALIDATION_ERROR");
        try
        {
            var result = await access.LookupProductionAsync(accessor.Context.CompanyId, body.Cuit, ct);
            var person = result.Lookup.Person;
            return Results.Ok(new
            {
                environment = "production",
                authenticated = true,
                found = person is not null,
                name = person?.Name,
                address = person?.Address,
                taxStatus = person?.TaxStatus,
                notice = person is null ? "ARCA no devolvió una ficha activa y completa para este CUIT." : result.Lookup.Detail
            });
        }
        catch (ArcaRegistryConfigurationException e) { return Error(409, e.Code); }
        catch (ArcaWsaaFaultException e) { return Error(400, e.Code.EndsWith("coe.notAuthorized", StringComparison.OrdinalIgnoreCase) ? "REGISTRY_NOT_AUTHORIZED" : e.Code.EndsWith("coe.alreadyAuthenticated", StringComparison.OrdinalIgnoreCase) ? "REGISTRY_TICKET_IN_USE" : "REGISTRY_AUTHENTICATION_FAILED"); }
        catch (Exception e) when (!ct.IsCancellationRequested && e is HttpRequestException or TaskCanceledException or InvalidDataException or IOException or CryptographicException or System.Xml.XmlException) { return Error(502, "REGISTRY_UNAVAILABLE"); }
    }
    private static object Response(ArcaRegistrySettings? saved, Guid companyId, ArcaRegistrySettingsResolver resolver, DateTimeOffset now)
    {
        var accessible = false;
        if (saved?.ProtectedPfx is not null) { try { using var runtime = resolver.CreateRuntime(saved); using var certificate = runtime.LoadCertificate(); accessible = certificate.HasPrivateKey; } catch (Exception e) when (e is ArcaRegistryConfigurationException or CryptographicException or IOException) { } }
        return new
        {
            companyId,
            source = saved is null ? "none" : "database",
            environment = "production",
            representedCuit = saved?.RepresentedCuit ?? "",
            enabled = saved?.Enabled ?? false,
            updatedAtUtc = saved?.UpdatedAtUtc,
            certificate = saved?.CertificateSubject is null ? null : new
            {
                subject = saved.CertificateSubject,
                thumbprint = saved.CertificateThumbprint,
                validFromUtc = saved.CertificateNotBeforeUtc,
                expiresAtUtc = saved.CertificateNotAfterUtc,
                isExpired = saved.CertificateNotAfterUtc <= now,
                isAccessible = accessible
            }
        };
    }
    private static bool AllowedOrigin(HttpContext http) { var origin = http.Request.Headers.Origin.ToString(); return string.IsNullOrEmpty(origin) || RequestOriginValidator.IsAllowed(origin, http.Request); }
    private static IResult Error(int status, string code) => Results.Json(new { error = new { code, message = "No se pudo completar la configuración o consulta del padrón" } }, statusCode: status);
    private sealed record SaveRequest(string RepresentedCuit, bool Enabled, DateTimeOffset? ExpectedUpdatedAtUtc, string? ContentBase64 = null, string? Password = null);
    private sealed record ProbeRequest(string Cuit);
}
