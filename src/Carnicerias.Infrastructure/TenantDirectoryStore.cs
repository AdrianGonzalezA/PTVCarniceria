using System.Data.Common;
using Carnicerias.PlatformAccess;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace Carnicerias.Infrastructure;

/// <summary>Directory storage. Only the operator database role may register verified installations.</summary>
public sealed class TenantDirectoryStore(PlatformAccessDbContext db)
{
    private const string Projection = """
        "TenantId","CompanyId","Code","DisplayName","IssuerCuit","ConnectionSecretReference",
        "DataProtectionKeyReference","SchemaVersion","Status","Revision","CreatedAtUtc","UpdatedAtUtc"
        """;
    private const string SelectColumns = "SELECT " + Projection + " FROM saas_control.tenant_directory";

    public Task<TenantDirectoryEntry?> FindByIdAsync(Guid tenantId, CancellationToken cancellationToken = default)
        => FindAsync(SelectColumns + " WHERE \"TenantId\"=@identity",
            new NpgsqlParameter("identity", tenantId), cancellationToken);

    public Task<TenantDirectoryEntry?> FindByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        return FindAsync(SelectColumns + " WHERE \"Code\"=@identity",
            new NpgsqlParameter("identity", code), cancellationToken);
    }

    public Task<TenantDirectorySnapshot?> ReadLocalSnapshotAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var sql = "SELECT " + Projection + """
            ,(SELECT max("MigrationId") FROM public."__EFMigrationsHistory")
            ,(SELECT a."IssuerCuit" FROM platform_access.arca_company_settings a WHERE a."CompanyId"=d."CompanyId")
            ,COALESCE((SELECT c."IsActive" FROM platform_access.companies c
                WHERE c."Id"=d."CompanyId" AND c."Code"=d."Code"),false)
            ,EXISTS(SELECT 1 FROM saas_control.tenant_installations i
                WHERE i."TenantId"=d."TenantId" AND i."CompanyId"=d."CompanyId" AND i."Code"=d."Code")
            FROM saas_control.tenant_directory d WHERE d."TenantId"=@identity
            """;
        return ReadAsync(sql, new NpgsqlParameter("identity", tenantId), reader =>
            new TenantDirectorySnapshot(ReadEntry(reader), reader.IsDBNull(12) ? null : reader.GetString(12),
                reader.IsDBNull(13) ? null : reader.GetString(13), reader.GetBoolean(14), reader.GetBoolean(15)),
            cancellationToken);
    }

    public Task<TenantDirectoryEntry> RegisterVerifiedAsync(TenantDirectoryRegistration registration,
        DateTimeOffset now, CancellationToken cancellationToken = default)
        => RegisterCoreAsync(registration, now, true, cancellationToken);

    public async Task<TenantDirectoryEntry> RegisterFromVerifiedInstallationAsync(PlatformAccessDbContext installation,
        TenantDirectoryRegistration registration, DateTimeOffset now, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(installation);
        var local = new TenantDirectoryStore(installation);
        await local.VerifyInstallationAsync(registration, cancellationToken);
        var entry = await local.FindByIdAsync(registration.TenantId, cancellationToken);
        if (entry is null || !TenantDirectoryBinding.MatchesRegistration(entry.Registration, registration))
            throw new InvalidOperationException("TENANT_DIRECTORY_BINDING_MISMATCH");
        return await RegisterCoreAsync(registration, now, false, cancellationToken);
    }

    private async Task<TenantDirectoryEntry> RegisterCoreAsync(TenantDirectoryRegistration registration,
        DateTimeOffset now, bool verifyLocal, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(registration);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(1128352846,1413829716);", cancellationToken);
        if (verifyLocal) await VerifyInstallationAsync(registration, cancellationToken);
        var existing = await FindAsync(SelectColumns + " WHERE \"TenantId\"=@identity FOR UPDATE",
            new NpgsqlParameter("identity", registration.TenantId), cancellationToken);
        var next = existing is null
            ? new TenantDirectoryEntry(registration, TenantDirectoryStatus.Ready, 1, now, now)
            : existing.UpdateVerifiedMetadata(registration, now);
        if (ReferenceEquals(existing, next))
        {
            await transaction.CommitAsync(cancellationToken);
            return existing!;
        }
        if (existing is null)
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO saas_control.tenant_directory
                ("TenantId","CompanyId","Code","DisplayName","IssuerCuit","ConnectionSecretReference",
                 "DataProtectionKeyReference","SchemaVersion","Status","Revision","CreatedAtUtc","UpdatedAtUtc")
                VALUES ({registration.TenantId},{registration.CompanyId},{registration.Code},{registration.DisplayName},
                    {registration.IssuerCuit},{registration.ConnectionSecretReference},{registration.DataProtectionKeyReference},
                    {registration.SchemaVersion},{"ready"},{next.Revision},{next.CreatedAtUtc},{next.UpdatedAtUtc})
                """, cancellationToken);
        }
        else
        {
            var updated = await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE saas_control.tenant_directory SET "DisplayName"={registration.DisplayName},
                    "SchemaVersion"={registration.SchemaVersion},"Revision"={next.Revision},"UpdatedAtUtc"={next.UpdatedAtUtc}
                WHERE "TenantId"={registration.TenantId} AND "Revision"={existing.Revision}
                """, cancellationToken);
            if (updated != 1) throw new InvalidOperationException("TENANT_DIRECTORY_REVISION_CONFLICT");
        }
        var result = await FindByIdAsync(registration.TenantId, cancellationToken)
            ?? throw new InvalidOperationException("TENANT_DIRECTORY_REGISTRATION_UNAVAILABLE");
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    private async Task VerifyInstallationAsync(TenantDirectoryRegistration registration, CancellationToken cancellationToken)
    {
        var companies = await db.Companies.AsNoTracking().Select(c => new { c.Id, c.Code, c.IsActive })
            .Take(2).ToArrayAsync(cancellationToken);
        var cuit = await db.ArcaCompanySettings.AsNoTracking().Where(x => x.CompanyId == registration.CompanyId)
            .Select(x => x.IssuerCuit).SingleOrDefaultAsync(cancellationToken);
        var schema = (await db.Database.GetAppliedMigrationsAsync(cancellationToken)).LastOrDefault();
        var bindings = await db.Database.SqlQueryRaw<int>(
            """
            SELECT count(*)::integer AS "Value" FROM saas_control.tenant_installations
            WHERE "TenantId"=@tenant AND "CompanyId"=@company AND "Code"=@code
            """, new NpgsqlParameter("tenant", registration.TenantId),
            new NpgsqlParameter("company", registration.CompanyId), new NpgsqlParameter("code", registration.Code))
            .SingleAsync(cancellationToken);
        if (companies.Length != 1 || companies[0].Id != registration.CompanyId ||
            companies[0].Code != registration.Code || !companies[0].IsActive ||
            cuit != registration.IssuerCuit || schema != registration.SchemaVersion || bindings != 1)
            throw new InvalidOperationException("TENANT_DIRECTORY_BINDING_MISMATCH");
    }

    private Task<TenantDirectoryEntry?> FindAsync(string sql, NpgsqlParameter identity,
        CancellationToken cancellationToken) => ReadAsync(sql, identity, ReadEntry, cancellationToken);

    private async Task<T?> ReadAsync<T>(string sql, NpgsqlParameter identity, Func<DbDataReader, T> map,
        CancellationToken cancellationToken) where T : class
    {
        await db.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandText = sql;
            command.Transaction = db.Database.CurrentTransaction?.GetDbTransaction();
            command.Parameters.Add(identity);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken)) return null;
            return map(reader);
        }
        finally { await db.Database.CloseConnectionAsync(); }
    }

    private static TenantDirectoryEntry ReadEntry(DbDataReader reader)
    {
        var registration = new TenantDirectoryRegistration(reader.GetGuid(0), reader.GetGuid(1),
            reader.GetString(2), reader.GetString(3), reader.GetString(4), reader.GetString(5),
            reader.GetString(6), reader.GetString(7));
        var status = reader.GetString(8) switch
        {
            "ready" => TenantDirectoryStatus.Ready,
            "unavailable" => TenantDirectoryStatus.Unavailable,
            _ => throw new InvalidDataException("Unknown tenant directory status.")
        };
        return new TenantDirectoryEntry(registration, status, reader.GetInt64(9),
            reader.GetFieldValue<DateTimeOffset>(10), reader.GetFieldValue<DateTimeOffset>(11));
    }
}
