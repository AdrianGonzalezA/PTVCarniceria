using Npgsql;

namespace Carnicerias.Infrastructure;

public sealed partial class SaasControlStore
{
    public async Task<IReadOnlyList<SaasTenantSummary>> ListTenantsAsync(CancellationToken ct = default)
    {
        await using var connection = await OpenAsync(ct);
        await using var command = new NpgsqlCommand("""
            SELECT COALESCE(d."TenantId",j."TenantId"),COALESCE(d."CompanyId",j."CompanyId"),
                COALESCE(d."Code",j."Code"),COALESCE(d."DisplayName",j."Name"),COALESCE(d."IssuerCuit",j."IssuerCuit"),
                CASE WHEN d."Status"='unavailable' THEN 'unavailable' ELSE COALESCE(j."Status",d."Status") END,j."RequestId",j."ErrorCode",COALESCE(j."CreatedAtUtc",d."CreatedAtUtc")
            FROM saas_control.tenant_directory d FULL JOIN saas_operator.tenant_provisioning_jobs j ON j."TenantId"=d."TenantId"
            ORDER BY COALESCE(j."CreatedAtUtc",d."CreatedAtUtc") DESC LIMIT 200
            """, connection);
        await using var reader = await command.ExecuteReaderAsync(ct);
        var results = new List<SaasTenantSummary>();
        while (await reader.ReadAsync(ct)) results.Add(new(reader.GetGuid(0),reader.GetGuid(1),reader.GetString(2),
            reader.GetString(3),reader.GetString(4),reader.GetString(5),reader.IsDBNull(6)?null:reader.GetGuid(6),
            reader.IsDBNull(7)?null:reader.GetString(7),reader.GetFieldValue<DateTimeOffset>(8)));
        return results;
    }

    public async Task<bool> RetryAsync(Guid requestId, Guid operatorId, DateTimeOffset now, CancellationToken ct = default)
    {
        await using var connection = await OpenAsync(ct);
        await using var command = new NpgsqlCommand("""
            UPDATE saas_operator.tenant_provisioning_jobs SET "Status"='pending',"ErrorCode"=NULL,
                "UpdatedAtUtc"=@now,"LastRetriedBy"=@operator WHERE "RequestId"=@id AND "Status"='failed'
            """,connection);
        command.Parameters.AddWithValue("id",requestId);command.Parameters.AddWithValue("operator",operatorId);
        command.Parameters.AddWithValue("now",now);return await command.ExecuteNonQueryAsync(ct)==1;
    }

    public async Task<IReadOnlyList<Guid>> PendingJobsAsync(CancellationToken ct = default)
    {
        await using var connection = await OpenAsync(ct);
        await using var command = new NpgsqlCommand("""
            SELECT "RequestId" FROM saas_operator.tenant_provisioning_jobs
            WHERE "Status" IN ('pending','provisioning') ORDER BY "CreatedAtUtc" LIMIT 20
            """,connection);
        await using var reader = await command.ExecuteReaderAsync(ct);
        var result = new List<Guid>();while(await reader.ReadAsync(ct))result.Add(reader.GetGuid(0));return result;
    }

    public async Task SetJobStateAsync(Guid id, string status, string? errorCode = null, CancellationToken ct = default)
    {
        if(status is not ("provisioning" or "ready" or "failed"))throw new ArgumentException("Invalid job state.",nameof(status));
        await using var connection = await OpenAsync(ct);
        await using var command = new NpgsqlCommand("""
            UPDATE saas_operator.tenant_provisioning_jobs SET "Status"=@status,"ErrorCode"=@error,
                "UpdatedAtUtc"=@now,"Attempts"="Attempts"+CASE WHEN @status='provisioning' THEN 1 ELSE 0 END
            WHERE "RequestId"=@id AND "Status" IN ('pending','provisioning')
            """,connection);
        command.Parameters.AddWithValue("id",id);command.Parameters.AddWithValue("status",status);
        command.Parameters.Add(new NpgsqlParameter("error",NpgsqlTypes.NpgsqlDbType.Varchar){Value=(object?)errorCode??DBNull.Value});
        command.Parameters.AddWithValue("now",DateTimeOffset.UtcNow);
        if(await command.ExecuteNonQueryAsync(ct)!=1)throw new InvalidOperationException("PROVISIONING_STATE_CHANGED");
    }
}
