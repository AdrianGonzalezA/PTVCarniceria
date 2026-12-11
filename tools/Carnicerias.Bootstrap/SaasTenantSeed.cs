using Carnicerias.Infrastructure;
using Carnicerias.PlatformAccess;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace Carnicerias.Bootstrap;

internal static class SaasTenantSeed
{
    public static async Task<TenantDirectoryRegistration> InitializeAsync(SaasTenantSpecification spec,string connectionString,CancellationToken ct)
    {
        var names=SaasTenantResourceNames.For(spec.TenantId);var connection=new NpgsqlConnectionStringBuilder(connectionString);
        if(connection.Host!="db"||connection.Port!=5432||connection.Database!=names.Database||connection.Username!=names.OwnerRole)
            throw new InvalidOperationException("TENANT_SEED_TARGET_MISMATCH");
        await using var db=new PlatformAccessDbContext(new DbContextOptionsBuilder<PlatformAccessDbContext>().UseNpgsql(connectionString).Options);
        db.Database.SetCommandTimeout(120);await db.Database.MigrateAsync(ct);
        await ResourceAsync(db,"TerminalActivation.sql",ct);await ResourceAsync(db,"CloudLabInstallation.sql",ct);await ResourceAsync(db,"CloudTenantDirectory.sql",ct);
        var existing=await db.Companies.AsNoTracking().ToArrayAsync(ct);
        if(existing.Length==0)
        {
            await using var transaction=await db.Database.BeginTransactionAsync(ct);
            var now=DateTimeOffset.UtcNow;var company=Company.CreateWithId(spec.CompanyId,spec.Name,spec.Code);
            var admin=UserIdentity.CreateForCompany(company.Id,spec.AdminUsername,spec.AdminEmail,spec.AdminPasswordHash);
            var administrator=new Role("administrator","Administrador");var cashier=new Role("cashier","Cajero");
            var existingPermissions=await db.Permissions.ToDictionaryAsync(p=>p.Code,ct);
            var permissions=PlatformPermissionCatalog.CreateDefaultPermissions().Select(p=>existingPermissions.GetValueOrDefault(p.Code)??p).ToArray();
            db.AddRange(company,admin,administrator,cashier);
            db.Permissions.AddRange(permissions.Where(p=>!existingPermissions.ContainsKey(p.Code)));
            db.RolePermissions.AddRange(permissions.Select(p=>new RoleCapability(administrator.Id,p.Id)));
            db.UserAssignments.Add(new UserAssignment(admin.Id,administrator.Id,company.Id));
            db.CompanyPresentations.Add(new CompanyPresentation(company.Id,company.Name,null,null,null,null,null,null,admin.Id,now));
            db.ArcaCompanySettings.Add(new ArcaCompanySettings(company.Id,spec.IssuerCuit,1,company.Name,
                "Pendiente de configurar",null,null,admin.Id,now));
            db.PriceLists.Add(new PriceList(company.Id,"Mostrador"));
            db.TaxCatalogEntries.AddRange(new TaxCatalogEntry(company.Id,"IVA21","IVA 21%",TaxKind.Vat,21,admin.Id,now),
                new TaxCatalogEntry(company.Id,"IVA105","IVA 10,5%",TaxKind.Vat,10.5m,admin.Id,now));
            await db.SaveChangesAsync(ct);
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO saas_control.tenant_installations ("TenantId","CompanyId","Code","CreatedAtUtc")
                VALUES ({spec.TenantId},{spec.CompanyId},{spec.Code},{now})
                """,ct);
            await transaction.CommitAsync(ct);
        }
        else if(existing.Length!=1||existing[0].Id!=spec.CompanyId||existing[0].Code!=spec.Code)
            throw new InvalidOperationException("TENANT_SEED_IDENTITY_CONFLICT");
        var schema=(await db.Database.GetAppliedMigrationsAsync(ct)).Last();
        var registration=new TenantDirectoryRegistration(spec.TenantId,spec.CompanyId,spec.Code,
            (await db.Companies.AsNoTracking().SingleAsync(ct)).Name,spec.IssuerCuit,names.ConnectionReference,names.KeyReference,schema);
        await new TenantDirectoryStore(db).RegisterVerifiedAsync(registration,DateTimeOffset.UtcNow,ct);
        return registration;
    }
    internal static async Task ResourceAsync(PlatformAccessDbContext db,string name,CancellationToken ct)
    {
        using var resource=typeof(SaasTenantSeed).Assembly.GetManifestResourceStream("Carnicerias.Bootstrap."+name)!;
        using var reader=new StreamReader(resource);await db.Database.OpenConnectionAsync(ct);
        try
        {
            await using var command=db.Database.GetDbConnection().CreateCommand();command.CommandText=await reader.ReadToEndAsync(ct);
            command.Transaction=db.Database.CurrentTransaction?.GetDbTransaction();await command.ExecuteNonQueryAsync(ct);
        }
        finally{await db.Database.CloseConnectionAsync();}
    }
}
