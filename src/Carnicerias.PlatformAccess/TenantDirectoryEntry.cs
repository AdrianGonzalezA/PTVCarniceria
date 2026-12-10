namespace Carnicerias.PlatformAccess;

public enum TenantDirectoryStatus { Ready, Unavailable }

/// <summary>Control metadata only. Resource references are logical names, never secrets or paths.</summary>
public sealed record TenantDirectoryRegistration
{
    public TenantDirectoryRegistration(Guid tenantId, Guid companyId, string code, string displayName,
        string issuerCuit, string connectionSecretReference, string dataProtectionKeyReference, string schemaVersion)
    {
        if (tenantId == Guid.Empty || companyId == Guid.Empty)
            throw new ArgumentException("Tenant and company identities are required.");
        if (string.IsNullOrEmpty(code) || code.Length is < 2 or > 40 || code[0] == '-' || code[^1] == '-' ||
            code.Any(c => !char.IsAsciiLetterUpper(c) && !char.IsAsciiDigit(c) && c != '-'))
            throw new ArgumentException("A canonical company code is required.", nameof(code));
        if (string.IsNullOrWhiteSpace(displayName) || displayName.Trim().Length > 200 || displayName.Any(char.IsControl))
            throw new ArgumentException("A company display name is required.", nameof(displayName));
        if (issuerCuit is null || issuerCuit.Length != 11 || !issuerCuit.All(char.IsAsciiDigit))
            throw new ArgumentException("An 11-digit issuer CUIT is required.", nameof(issuerCuit));
        if (string.IsNullOrEmpty(schemaVersion) || schemaVersion.Length is < 16 or > 150 ||
            !schemaVersion[..14].All(char.IsAsciiDigit) || schemaVersion[14] != '_' ||
            schemaVersion[15..].Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
            throw new ArgumentException("An applied migration identifier is required.", nameof(schemaVersion));
        TenantId = tenantId; CompanyId = companyId; Code = code; DisplayName = displayName.Trim();
        IssuerCuit = issuerCuit; SchemaVersion = schemaVersion;
        ConnectionSecretReference = ResourceReference(connectionSecretReference);
        DataProtectionKeyReference = ResourceReference(dataProtectionKeyReference);
    }

    public Guid TenantId { get; }
    public Guid CompanyId { get; }
    public string Code { get; }
    public string DisplayName { get; }
    public string IssuerCuit { get; }
    public string ConnectionSecretReference { get; }
    public string DataProtectionKeyReference { get; }
    public string SchemaVersion { get; }

    public bool HasSameIdentityAndResources(TenantDirectoryRegistration other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return TenantId == other.TenantId && CompanyId == other.CompanyId && Code == other.Code &&
            IssuerCuit == other.IssuerCuit && ConnectionSecretReference == other.ConnectionSecretReference &&
            DataProtectionKeyReference == other.DataProtectionKeyReference;
    }

    public override string ToString() => $"TenantDirectoryRegistration({Code})";

    private static string ResourceReference(string value)
    {
        if (string.IsNullOrEmpty(value) || value.Length > 80 || !char.IsAsciiLetterLower(value[0]) ||
            value.Any(c => !char.IsAsciiLetterLower(c) && !char.IsAsciiDigit(c) && c is not '-' and not '_'))
            throw new ArgumentException("A logical resource reference is required.", nameof(value));
        return value;
    }
}

public sealed class TenantDirectoryEntry
{
    public TenantDirectoryEntry(TenantDirectoryRegistration registration, TenantDirectoryStatus status,
        long revision, DateTimeOffset createdAtUtc, DateTimeOffset updatedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(registration);
        if (!Enum.IsDefined(status)) throw new ArgumentOutOfRangeException(nameof(status));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(revision);
        if (updatedAtUtc < createdAtUtc) throw new ArgumentException("Directory timestamps are inconsistent.");
        Registration = registration; Status = status; Revision = revision;
        CreatedAtUtc = createdAtUtc.ToUniversalTime(); UpdatedAtUtc = updatedAtUtc.ToUniversalTime();
    }

    public TenantDirectoryEntry UpdateVerifiedMetadata(TenantDirectoryRegistration registration, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(registration);
        if (!Registration.HasSameIdentityAndResources(registration))
            throw new InvalidOperationException("TENANT_DIRECTORY_IDENTITY_CONFLICT");
        if (Registration == registration) return this;
        var updatedAt = now.ToUniversalTime() < UpdatedAtUtc ? UpdatedAtUtc : now.ToUniversalTime();
        return new TenantDirectoryEntry(registration, Status, checked(Revision + 1), CreatedAtUtc, updatedAt);
    }

    public TenantDirectoryRegistration Registration { get; }
    public TenantDirectoryStatus Status { get; }
    public long Revision { get; }
    public DateTimeOffset CreatedAtUtc { get; }
    public DateTimeOffset UpdatedAtUtc { get; }
}

public sealed record TenantDirectorySnapshot(TenantDirectoryEntry Entry, string? AppliedSchemaVersion,
    string? CurrentIssuerCuit, bool CompanyIsActive, bool InstallationMatches)
{
    public override string ToString() => nameof(TenantDirectorySnapshot);
}

public static class TenantDirectoryBinding
{
    public static bool MatchesRegistration(TenantDirectoryRegistration local, TenantDirectoryRegistration expected)
    {
        ArgumentNullException.ThrowIfNull(local); ArgumentNullException.ThrowIfNull(expected);
        return local.HasSameIdentityAndResources(expected) && local.SchemaVersion == expected.SchemaVersion;
    }

    public static bool MatchesInstallation(TenantDirectorySnapshot? snapshot, Guid tenantId, Guid companyId,
        string code, string connectionReference, string keyReference, string? compiledSchema) =>
        snapshot is not null &&
        Matches(snapshot.Entry, tenantId, companyId, code, connectionReference, keyReference) &&
        snapshot.CompanyIsActive && snapshot.InstallationMatches &&
        snapshot.Entry.Registration.SchemaVersion == compiledSchema &&
        snapshot.AppliedSchemaVersion == compiledSchema &&
        snapshot.CurrentIssuerCuit == snapshot.Entry.Registration.IssuerCuit;

    public static bool AllowsFiscalIdentity(TenantDirectoryEntry? entry, Guid companyId, string? issuerCuit) =>
        entry is { Status: TenantDirectoryStatus.Ready } &&
        entry.Registration.CompanyId == companyId && entry.Registration.IssuerCuit == issuerCuit;


    public static bool Matches(TenantDirectoryEntry? entry, Guid tenantId, Guid companyId, string code,
        string connectionReference, string keyReference) =>
        entry is { Status: TenantDirectoryStatus.Ready } &&
        entry.Registration.TenantId == tenantId && entry.Registration.CompanyId == companyId &&
        entry.Registration.Code == code && entry.Registration.ConnectionSecretReference == connectionReference &&
        entry.Registration.DataProtectionKeyReference == keyReference;
}
