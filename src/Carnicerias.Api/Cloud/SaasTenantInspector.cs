using Carnicerias.Infrastructure;
using Carnicerias.PlatformAccess;
using Microsoft.EntityFrameworkCore;

namespace Carnicerias.Api.Cloud;

public sealed record SaasTerminalInfo(Guid Id,string Name,bool IsActive);
public sealed record SaasBranchInfo(Guid Id,string Name,bool IsActive,IReadOnlyList<SaasTerminalInfo> Terminals);

public sealed class SaasTenantInspector(SaasOperatorSettings control,ICloudTenantResolver router)
{
    public async Task<IReadOnlyList<SaasBranchInfo>?> StructureAsync(Guid tenantId,CancellationToken ct)
    {
        await using var directoryDb=new PlatformAccessDbContext(new DbContextOptionsBuilder<PlatformAccessDbContext>().UseNpgsql(control.ConnectionString).Options);
        var entry=await new TenantDirectoryStore(directoryDb).FindByIdAsync(tenantId,ct);
        if(entry is null)return null;
        var tenant=await router.ResolveAsync(entry.Registration.Code,ct)??throw new InvalidOperationException("Tenant unavailable.");
        if(tenant.TenantId!=tenantId)throw new InvalidOperationException("Tenant mismatch.");
        await using var db=new PlatformAccessDbContext(new DbContextOptionsBuilder<PlatformAccessDbContext>().UseNpgsql(tenant.ConnectionString).Options);
        var snapshot=await new TenantDirectoryStore(db).ReadLocalSnapshotAsync(tenantId,ct);
        if(!TenantDirectoryBinding.MatchesInstallation(snapshot,tenantId,tenant.CompanyId,tenant.Code,tenant.ConnectionSecretReference,
            tenant.DataProtectionKeyReference,db.Database.GetMigrations().LastOrDefault())||
            snapshot is null||!TenantDirectoryBinding.MatchesRegistration(snapshot.Entry.Registration,entry.Registration))
            throw new InvalidOperationException("Tenant binding mismatch.");
        var branches=await db.Branches.AsNoTracking().Where(b=>b.CompanyId==tenant.CompanyId).OrderBy(b=>b.Name).ToArrayAsync(ct);
        var terminals=await db.PosTerminals.AsNoTracking().Where(t=>t.CompanyId==tenant.CompanyId&&!t.IsHistorical)
            .Select(t=>new{t.Id,t.BranchId,t.Name,t.IsActive}).ToArrayAsync(ct);
        return branches.Select(b=>new SaasBranchInfo(b.Id,b.Name,b.IsActive,terminals.Where(t=>t.BranchId==b.Id)
            .Select(t=>new SaasTerminalInfo(t.Id,t.Name,t.IsActive)).ToArray())).ToArray();
    }
}
