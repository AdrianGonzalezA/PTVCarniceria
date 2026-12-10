using System.Security.Cryptography;
using Carnicerias.Infrastructure;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Carnicerias.Api.Cloud;

public static class CloudTenantValidation
{
    public static async Task<bool> MatchesAsync(PlatformAccessDbContext db, CloudTenantSettings tenant,
        CancellationToken cancellationToken = default)
    {
        var companies = await db.Companies.AsNoTracking()
            .Select(c => new { c.Id, c.Code, c.IsActive }).Take(2).ToArrayAsync(cancellationToken);
        if (companies.Length != 1 || companies[0].Id != tenant.CompanyId ||
            companies[0].Code != tenant.Code || !companies[0].IsActive) return false;
        return await db.Database.SqlQueryRaw<int>(
            "SELECT count(*)::integer AS \"Value\" FROM saas_control.tenant_installations WHERE \"TenantId\"=@tenant AND \"CompanyId\"=@company AND \"Code\"=@code",
            new NpgsqlParameter("tenant", tenant.TenantId), new NpgsqlParameter("company", tenant.CompanyId),
            new NpgsqlParameter("code", tenant.Code)).SingleAsync(cancellationToken) == 1;
    }

    public static async Task<bool> CanReadIntegrationsAsync(PlatformAccessDbContext db, CloudTenantSettings tenant,
        IDataProtectionProvider protection, CancellationToken cancellationToken = default)
    {
        if (!tenant.IntegrationsEnabled) return true;
        var fiscal = await db.ArcaCompanySettings.AsNoTracking().SingleOrDefaultAsync(x => x.CompanyId == tenant.CompanyId, cancellationToken);
        var registry = await db.ArcaRegistrySettings.AsNoTracking().SingleOrDefaultAsync(x => x.CompanyId == tenant.CompanyId, cancellationToken);
        var payments = await db.MercadoPagoGatewaySettings.AsNoTracking().SingleOrDefaultAsync(x => x.CompanyId == tenant.CompanyId, cancellationToken);
        if (fiscal?.ProtectedPfx is not { Length: > 0 } || registry?.ProtectedPfx is not { Length: > 0 } ||
            payments?.ProtectedAccessToken is not { Length: > 0 }) return false;
        try
        {
            foreach (var (bytes, purpose) in new[]
            {
                (fiscal.ProtectedPfx, "Carnicerias.Arca.Pfx.v1"), (fiscal.ProtectedPassword, "Carnicerias.Arca.Pfx.v1"),
                (registry.ProtectedPfx, "Carnicerias.Arca.Registry.Pfx.v1"), (registry.ProtectedPassword, "Carnicerias.Arca.Registry.Pfx.v1"),
                (payments.ProtectedAccessToken, "Carnicerias.MercadoPago.Credentials.v1"),
                (payments.ProtectedWebhookSecret, "Carnicerias.MercadoPago.Credentials.v1")
            })
            {
                if (bytes is null) continue;
                var clear = protection.CreateProtector(purpose).Unprotect(bytes);
                CryptographicOperations.ZeroMemory(clear);
            }
            return true;
        }
        catch (CryptographicException) { return false; }
    }
}
