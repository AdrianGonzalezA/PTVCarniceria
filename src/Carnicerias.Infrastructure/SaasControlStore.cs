using Carnicerias.PlatformAccess;
using Npgsql;

namespace Carnicerias.Infrastructure;

public sealed record SaasProvisioningJob(SaasTenantSpecification Specification, string Status, int Attempts, string? ErrorCode)
{
    public override string ToString() => $"SaasProvisioningJob({Specification.Code}, {Status})";
}
public sealed record SaasTenantSummary(Guid TenantId, Guid CompanyId, string Code, string Name, string IssuerCuit,
    string Status, Guid? RequestId, string? ErrorCode, DateTimeOffset CreatedAtUtc);

/// <summary>Control plane connection only; no dependency on the tenant request context.</summary>
public sealed partial class SaasControlStore(string connectionString)
{
    private const string JobColumns = """
        "RequestId","TenantId","CompanyId","Name","Code","IssuerCuit","AdminUsername","AdminEmail",
        "AdminPasswordHash","RequestedBy","Status","Attempts","ErrorCode"
        """;
    public async Task<SaasProvisioningJob?> GetJobAsync(Guid requestId, CancellationToken ct = default)
    {
        await using var connection = await OpenAsync(ct);
        await using var command = new NpgsqlCommand("SELECT " + JobColumns + " FROM saas_operator.tenant_provisioning_jobs WHERE \"RequestId\"=@id", connection);
        command.Parameters.AddWithValue("id", requestId);
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? ReadJob(reader) : null;
    }

    public async Task<SaasProvisioningJob> EnqueueAsync(SaasTenantSpecification spec, IPasswordHasher hasher,
        string submittedPassword, DateTimeOffset now, CancellationToken ct = default)
    {
        await using var connection = await OpenAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        await using (var gate = new NpgsqlCommand("SELECT pg_advisory_xact_lock(1128352846,1396789843)", connection, transaction))
            await gate.ExecuteNonQueryAsync(ct);
        await using (var existing = new NpgsqlCommand("SELECT " + JobColumns + " FROM saas_operator.tenant_provisioning_jobs WHERE \"RequestId\"=@id FOR UPDATE", connection, transaction))
        {
            existing.Parameters.AddWithValue("id", spec.RequestId);
            await using var reader = await existing.ExecuteReaderAsync(ct);
            if (await reader.ReadAsync(ct))
            {
                var job = ReadJob(reader); var first = job.Specification;
                if (first.Code != spec.Code || first.Name != spec.Name || first.IssuerCuit != spec.IssuerCuit ||
                    first.AdminUsername != spec.AdminUsername || first.AdminEmail != spec.AdminEmail ||
                    first.RequestedBy != spec.RequestedBy || !hasher.Verify(submittedPassword, first.AdminPasswordHash))
                    throw new InvalidOperationException("IDEMPOTENCY_KEY_REUSED");
                return job;
            }
        }
        await using (var reserved = new NpgsqlCommand("""
            SELECT EXISTS(SELECT 1 FROM saas_control.tenant_directory WHERE "Code"=@code OR "IssuerCuit"=@cuit)
                OR EXISTS(SELECT 1 FROM saas_operator.tenant_provisioning_jobs WHERE "Code"=@code OR "IssuerCuit"=@cuit)
            """, connection, transaction))
        {
            reserved.Parameters.AddWithValue("code", spec.Code); reserved.Parameters.AddWithValue("cuit", spec.IssuerCuit);
            if ((bool)(await reserved.ExecuteScalarAsync(ct))!) throw new InvalidOperationException("TENANT_IDENTITY_ALREADY_RESERVED");
        }
        await using var insert = new NpgsqlCommand("""
            INSERT INTO saas_operator.tenant_provisioning_jobs
            ("RequestId","TenantId","CompanyId","Name","Code","IssuerCuit","AdminUsername","AdminEmail","AdminPasswordHash",
             "RequestedBy","Status","CreatedAtUtc","UpdatedAtUtc")
            VALUES (@request,@tenant,@company,@name,@code,@cuit,@username,@email,@hash,@operator,'pending',@now,@now)
            """, connection, transaction);
        insert.Parameters.AddWithValue("request", spec.RequestId); insert.Parameters.AddWithValue("tenant", spec.TenantId);
        insert.Parameters.AddWithValue("company", spec.CompanyId); insert.Parameters.AddWithValue("name", spec.Name);
        insert.Parameters.AddWithValue("code", spec.Code); insert.Parameters.AddWithValue("cuit", spec.IssuerCuit);
        insert.Parameters.AddWithValue("username", spec.AdminUsername); insert.Parameters.AddWithValue("email", spec.AdminEmail);
        insert.Parameters.AddWithValue("hash", spec.AdminPasswordHash); insert.Parameters.AddWithValue("operator", spec.RequestedBy);
        insert.Parameters.AddWithValue("now", now);
        await insert.ExecuteNonQueryAsync(ct); await transaction.CommitAsync(ct);
        return new(spec, "pending", 0, null);
    }

    private async Task<NpgsqlConnection> OpenAsync(CancellationToken ct)
    {
        var connection = new NpgsqlConnection(connectionString);
        try { await connection.OpenAsync(ct); return connection; }
        catch { await connection.DisposeAsync(); throw; }
    }
    private static SaasProvisioningJob ReadJob(NpgsqlDataReader reader) => new(new(reader.GetGuid(0), reader.GetGuid(1),
        reader.GetGuid(2), reader.GetString(3), reader.GetString(4), reader.GetString(5), reader.GetString(6), reader.GetString(7),
        reader.GetString(8), reader.GetGuid(9)), reader.GetString(10), reader.GetInt32(11), reader.IsDBNull(12) ? null : reader.GetString(12));
}
