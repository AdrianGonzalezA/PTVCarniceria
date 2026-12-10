using System.Text;
using System.Net.Mail;

namespace Carnicerias.PlatformAccess;

public sealed record SaasTenantSpecification
{
    public SaasTenantSpecification(Guid requestId, Guid tenantId, Guid companyId, string name, string code,
        string issuerCuit, string adminUsername, string adminEmail, string adminPasswordHash, Guid requestedBy)
    {
        if (requestId == Guid.Empty || tenantId == Guid.Empty || companyId == Guid.Empty || requestedBy == Guid.Empty)
            throw new ArgumentException("Provisioning identities are required.");
        adminUsername = (adminUsername ?? "").Trim().Normalize(NormalizationForm.FormKC);
        adminEmail = (adminEmail ?? "").Trim().Normalize(NormalizationForm.FormKC);
        Code = code?.Trim().ToUpperInvariant() ?? "";
        if (Code.Length is < 2 or > 40 || Code[0] == '-' || Code[^1] == '-' ||
            Code.Any(c => !char.IsAsciiLetterUpper(c) && !char.IsAsciiDigit(c) && c != '-'))
            throw new ArgumentException("Invalid company code.");
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 200 || name.Any(char.IsControl) ||
            issuerCuit is null || issuerCuit.Length != 11 || !issuerCuit.All(char.IsAsciiDigit) ||
            string.IsNullOrWhiteSpace(adminUsername) || adminUsername.Trim().Length > 100 ||
            adminUsername.Any(char.IsControl) || adminUsername.Contains('@', StringComparison.Ordinal) ||
            string.IsNullOrWhiteSpace(adminEmail) || adminEmail.Length > 320 || !MailAddress.TryCreate(adminEmail.Trim(), out var address) ||
            !string.Equals(address.Address, adminEmail.Trim(), StringComparison.OrdinalIgnoreCase) ||
            adminPasswordHash is null || !adminPasswordHash.StartsWith("$argon2id$", StringComparison.Ordinal) || adminPasswordHash.Length > 256)
            throw new ArgumentException("Invalid company provisioning details.");
        RequestId = requestId; TenantId = tenantId; CompanyId = companyId; Name = name.Trim(); IssuerCuit = issuerCuit;
        AdminUsername = adminUsername.Trim(); AdminEmail = adminEmail.Trim().ToLowerInvariant();
        AdminPasswordHash = adminPasswordHash; RequestedBy = requestedBy;
    }
    public Guid RequestId { get; }
    public Guid TenantId { get; }
    public Guid CompanyId { get; }
    public string Name { get; }
    public string Code { get; }
    public string IssuerCuit { get; }
    public string AdminUsername { get; }
    public string AdminEmail { get; }
    public string AdminPasswordHash { get; }
    public Guid RequestedBy { get; }
    public override string ToString() => $"SaasTenantSpecification({Code})";
}

public sealed record SaasTenantResourceNames(string Database, string OwnerRole, string RuntimeRole,
    string ConnectionReference, string KeyReference)
{
    public static SaasTenantResourceNames For(Guid tenantId)
    {
        if (tenantId == Guid.Empty) throw new ArgumentException("Tenant identity is required.", nameof(tenantId));
        var id = tenantId.ToString("N");
        return new("carnicerias_t_" + id, "ct_" + id + "_owner", "ct_" + id + "_app", "tenant-" + id + "-connection", "tenant-" + id + "-keys");
    }
}

public static class SaasTenantProvisioningPolicy
{
    public static bool CanRetry(string status) => status == "failed";
}
