using System.Security.Cryptography;
using System.Text;
using Carnicerias.PlatformAccess;
using Npgsql;

namespace Carnicerias.Infrastructure;

public sealed record SaasOperatorSession(Guid OperatorId, string Username, DateTimeOffset ExpiresAtUtc);
public sealed record CreatedSaasOperatorSession(string Credential, SaasOperatorSession Session)
{
    public override string ToString() => nameof(CreatedSaasOperatorSession);
}

public sealed partial class SaasControlStore
{
    private static readonly Lazy<string> DummyOperatorHash = new(() => new Argon2idPasswordHasher().Hash("not-a-real-operator-password"));
    public async Task<CreatedSaasOperatorSession?> LoginOperatorAsync(string credential, string password,
        IPasswordHasher hasher, DateTimeOffset now, CancellationToken ct = default)
    {
        await using var connection = await OpenAsync(ct);
        Guid? id = null; string? username = null; string? hash = null;
        await using (var command = new NpgsqlCommand("""
            SELECT "Id","Username","PasswordHash" FROM saas_operator.operator_users
            WHERE "NormalizedUsername"=@username AND "IsActive"
            """, connection))
        {
            command.Parameters.AddWithValue("username", credential.Trim().ToUpperInvariant());
            await using var reader = await command.ExecuteReaderAsync(ct);
            if (await reader.ReadAsync(ct)) { id = reader.GetGuid(0); username = reader.GetString(1); hash = reader.GetString(2); }
        }
        if (!hasher.Verify(password, hash ?? DummyOperatorHash.Value) || id is null) return null;
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+','-').Replace('/','_');
        var expiry = now.AddHours(8);
        await using var insert = new NpgsqlCommand("""
            INSERT INTO saas_operator.operator_sessions ("Id","OperatorId","CredentialHash","CreatedAtUtc","ExpiresAtUtc")
            VALUES (@id,@operator,@hash,@now,@expiry)
            """, connection);
        insert.Parameters.AddWithValue("id", Guid.NewGuid()); insert.Parameters.AddWithValue("operator", id.Value);
        insert.Parameters.AddWithValue("hash", HashOperatorCredential(token)); insert.Parameters.AddWithValue("now", now);
        insert.Parameters.AddWithValue("expiry", expiry); await insert.ExecuteNonQueryAsync(ct);
        return new(token, new(id.Value, username!, expiry));
    }

    public async Task<SaasOperatorSession?> FindOperatorSessionAsync(string? token, DateTimeOffset now, CancellationToken ct = default)
    {
        if (token is null || token.Length != 43 || token.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not '-' and not '_')) return null;
        await using var connection = await OpenAsync(ct);
        await using var command = new NpgsqlCommand("""
            SELECT u."Id",u."Username",s."ExpiresAtUtc" FROM saas_operator.operator_sessions s
            JOIN saas_operator.operator_users u ON u."Id"=s."OperatorId"
            WHERE s."CredentialHash"=@hash AND s."RevokedAtUtc" IS NULL AND s."ExpiresAtUtc">@now AND u."IsActive"
            """, connection);
        command.Parameters.AddWithValue("hash", HashOperatorCredential(token)); command.Parameters.AddWithValue("now", now);
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? new(reader.GetGuid(0), reader.GetString(1), reader.GetFieldValue<DateTimeOffset>(2)) : null;
    }

    public async Task RevokeOperatorSessionAsync(string token, DateTimeOffset now, CancellationToken ct = default)
    {
        await using var connection = await OpenAsync(ct);
        await using var command = new NpgsqlCommand("""
            UPDATE saas_operator.operator_sessions SET "RevokedAtUtc"=@now
            WHERE "CredentialHash"=@hash AND "RevokedAtUtc" IS NULL
            """, connection);
        command.Parameters.AddWithValue("hash", HashOperatorCredential(token)); command.Parameters.AddWithValue("now", now);
        await command.ExecuteNonQueryAsync(ct);
    }
    private static string HashOperatorCredential(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
