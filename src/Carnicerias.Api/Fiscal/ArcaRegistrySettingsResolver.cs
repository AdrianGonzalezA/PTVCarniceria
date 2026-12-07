using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Carnicerias.Infrastructure;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
namespace Carnicerias.Api.Fiscal;

public sealed class ArcaRegistryConfigurationException(string code) : InvalidOperationException(code)
{ public string Code { get; } = code; }

public sealed class ArcaRegistryRuntimeSettings(Guid companyId, string representedCuit, byte[] pfx, string? password) : IDisposable
{
    private byte[]? _pfx = pfx; private string? _password = password;
    public Guid CompanyId { get; } = companyId;
    public string RepresentedCuit { get; } = representedCuit;
    public X509Certificate2 LoadCertificate() => X509CertificateLoader.LoadPkcs12(
        _pfx ?? throw new ObjectDisposedException(nameof(ArcaRegistryRuntimeSettings)), _password, X509KeyStorageFlags.EphemeralKeySet);
    public void Dispose() { if (_pfx is not null) CryptographicOperations.ZeroMemory(_pfx); _pfx = null; _password = null; }
}

public sealed class ArcaRegistrySettingsResolver(PlatformAccessDbContext db, IDataProtectionProvider protection, TimeProvider time)
{
    private readonly IDataProtector _protector = protection.CreateProtector("Carnicerias.Arca.Registry.Pfx.v1");
    public byte[] Protect(byte[] value) => _protector.Protect(value);
    public ArcaRegistryRuntimeSettings CreateRuntime(ArcaRegistrySettings saved)
    {
        byte[]? pfx = null; byte[]? password = null;
        try
        {
            if (saved.ProtectedPfx is null) throw new ArcaRegistryConfigurationException("REGISTRY_CERTIFICATE_REQUIRED");
            pfx = _protector.Unprotect(saved.ProtectedPfx);
            password = saved.ProtectedPassword is null ? null : _protector.Unprotect(saved.ProtectedPassword);
            return new ArcaRegistryRuntimeSettings(saved.CompanyId, saved.RepresentedCuit, pfx, password is null ? null : Encoding.UTF8.GetString(password));
        }
        catch (CryptographicException) { if (pfx is not null) CryptographicOperations.ZeroMemory(pfx); throw new ArcaRegistryConfigurationException("REGISTRY_CERTIFICATE_REQUIRED"); }
        finally { if (password is not null) CryptographicOperations.ZeroMemory(password); }
    }
    public async Task<ArcaRegistryRuntimeSettings?> ResolveEnabledAsync(Guid companyId, CancellationToken ct)
    {
        var saved = await db.ArcaRegistrySettings.AsNoTracking().SingleOrDefaultAsync(s => s.CompanyId == companyId, ct);
        if (saved?.Enabled != true) return null;
        var now = time.GetUtcNow();
        if (saved.CertificateNotBeforeUtc is null || saved.CertificateNotAfterUtc is null || now < saved.CertificateNotBeforeUtc || now >= saved.CertificateNotAfterUtc)
            throw new ArcaRegistryConfigurationException("REGISTRY_CERTIFICATE_REQUIRED");
        return CreateRuntime(saved);
    }
}
