namespace Carnicerias.Api.Fiscal;

public sealed class ArcaProductionRegistryTicketProvider(ArcaWsaaClient wsaa, TimeProvider time, ArcaWsaaTicketCache cache) : IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Dictionary<string, ArcaAccessTicket> _tickets = [];
    public async Task<ArcaAccessTicket> GetAsync(ArcaRegistryRuntimeSettings settings, CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        try
        {
            using var certificate = settings.LoadCertificate(); var now = time.GetUtcNow();
            if (!certificate.HasPrivateKey || now < certificate.NotBefore || now >= certificate.NotAfter)
                throw new ArcaRegistryConfigurationException("REGISTRY_CERTIFICATE_REQUIRED");
            var key = $"production:{settings.CompanyId:N}:{settings.RepresentedCuit}:{certificate.Thumbprint}:{ArcaWsaaClient.RegistryService}";
            if (_tickets.TryGetValue(key, out var cached) && cached.ExpiresAtUtc > now.AddMinutes(5)) return cached;
            foreach (var stale in _tickets.Where(p => p.Value.ExpiresAtUtc <= now).Select(p => p.Key).ToArray()) _tickets.Remove(stale);
            var ticket = await cache.GetOrRequestAsync(key, settings.RepresentedCuit, time,
                token => wsaa.RequestProductionRegistryTicketAsync(certificate, settings.RepresentedCuit, token), ct);
            _tickets[key] = ticket; return ticket;
        }
        finally { _gate.Release(); }
    }
    public void Dispose() => _gate.Dispose();
}
