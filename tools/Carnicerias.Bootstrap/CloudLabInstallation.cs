using System.Text.Json.Nodes;
using Carnicerias.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Carnicerias.Bootstrap;

internal static class CloudLabInstallation
{
    public static async Task ValidateAsync(PlatformAccessDbContext db, JsonNode installation)
    {
        var companyId = Guid.Parse(installation["companyId"]!.GetValue<string>());
        var tenantId = Guid.Parse(installation["tenantId"]!.GetValue<string>());
        var code = installation["code"]!.GetValue<string>();
        var count = await db.Database.SqlQueryRaw<int>(
            "SELECT count(*)::integer AS \"Value\" FROM saas_control.tenant_installations WHERE \"TenantId\"=@tenant AND \"CompanyId\"=@company AND \"Code\"=@code",
            new NpgsqlParameter("tenant", tenantId), new NpgsqlParameter("company", companyId), new NpgsqlParameter("code", code)).SingleAsync();
        // Additional branches/registers are legitimate administrator changes.
        // The two provisioned identities and credentials are still checked below.
        if (count != 1 || code != "TORITO" || await db.Companies.CountAsync() != 1 ||
            await db.Branches.CountAsync(b => b.CompanyId == companyId) < 2 ||
            await db.PosTerminals.CountAsync(t => t.CompanyId == companyId && !t.IsHistorical) < 2)
            throw new InvalidOperationException("La identidad de instalación requiere recuperación.");
        var terminals = installation["terminals"]!.AsArray();
        if (terminals.Count != 2 || terminals.Select(t => t!["terminalId"]!.GetValue<string>()).Distinct().Count() != 2)
            throw new InvalidOperationException("Manifiesto de cajas inválido.");
        foreach (var terminal in terminals)
        {
            var id = Guid.Parse(terminal!["terminalId"]!.GetValue<string>());
            var branchId = Guid.Parse(terminal["branchId"]!.GetValue<string>());
            var hash = PosTerminalCredential.ComputeHash(terminal["credential"]!.GetValue<string>());
            if (!await db.PosTerminals.AnyAsync(t => t.Id == id && t.CompanyId == companyId &&
                    t.BranchId == branchId && t.CredentialHash == hash && t.IsActive))
                throw new InvalidOperationException("La credencial de caja requiere recuperación.");
        }
    }
}
