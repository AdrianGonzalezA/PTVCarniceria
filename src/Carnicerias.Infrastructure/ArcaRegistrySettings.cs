namespace Carnicerias.Infrastructure;

/// <summary>Independent production registry credential; contains no invoicing settings.</summary>
public sealed class ArcaRegistrySettings
{
    private ArcaRegistrySettings() { }
    public ArcaRegistrySettings(Guid companyId)
    {
        if (companyId == Guid.Empty) throw new ArgumentException("Company is required.");
        CompanyId = companyId;
    }
    public Guid CompanyId { get; private set; }
    public string RepresentedCuit { get; private set; } = string.Empty;
    public bool Enabled { get; private set; }
    public byte[]? ProtectedPfx { get; private set; }
    public byte[]? ProtectedPassword { get; private set; }
    public string? CertificateSubject { get; private set; }
    public string? CertificateThumbprint { get; private set; }
    public DateTimeOffset? CertificateNotBeforeUtc { get; private set; }
    public DateTimeOffset? CertificateNotAfterUtc { get; private set; }
    public Guid UpdatedByUserId { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public void Update(string representedCuit, bool enabled, Guid actor, DateTimeOffset now)
    {
        if (!ValidCuit(representedCuit) || actor == Guid.Empty) throw new ArgumentException("Invalid registry identification.");
        if (enabled && (ProtectedPfx is null || CertificateNotBeforeUtc is null || CertificateNotAfterUtc is null ||
            now < CertificateNotBeforeUtc || now >= CertificateNotAfterUtc))
            throw new InvalidOperationException("REGISTRY_CERTIFICATE_REQUIRED");
        RepresentedCuit = representedCuit; Enabled = enabled; Touch(actor, now);
    }
    public void AssignCertificate(byte[] encryptedPfx, byte[]? encryptedPassword, string subject, string thumbprint,
        DateTimeOffset notBefore, DateTimeOffset notAfter, Guid actor, DateTimeOffset now)
    {
        if (encryptedPfx.Length == 0 || string.IsNullOrWhiteSpace(subject) || subject.Length > 500 || thumbprint.Length != 40 ||
            !thumbprint.All(char.IsAsciiHexDigit) || notAfter <= notBefore || actor == Guid.Empty)
            throw new ArgumentException("Invalid registry certificate metadata.");
        ProtectedPfx = encryptedPfx; ProtectedPassword = encryptedPassword; CertificateSubject = subject;
        CertificateThumbprint = thumbprint.ToUpperInvariant(); CertificateNotBeforeUtc = notBefore.ToUniversalTime();
        CertificateNotAfterUtc = notAfter.ToUniversalTime(); Touch(actor, now);
    }
    private void Touch(Guid actor, DateTimeOffset now)
    {
        UpdatedByUserId = actor; var utc = now.ToUniversalTime(); UpdatedAtUtc = new DateTimeOffset(utc.Ticks - utc.Ticks % 10, TimeSpan.Zero);
    }
    private static bool ValidCuit(string? value)
    {
        if (value is null || value.Length != 11 || !value.All(char.IsAsciiDigit)) return false;
        int[] weights = [5, 4, 3, 2, 7, 6, 5, 4, 3, 2]; var sum = 0;
        for (var i = 0; i < weights.Length; i++) sum += (value[i] - '0') * weights[i];
        var check = 11 - sum % 11; return (check == 11 ? 0 : check == 10 ? 9 : check) == value[10] - '0';
    }
}
