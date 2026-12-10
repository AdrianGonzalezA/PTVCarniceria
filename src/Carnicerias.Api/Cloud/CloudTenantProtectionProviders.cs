using System.Collections.Concurrent;
using Microsoft.AspNetCore.DataProtection;

namespace Carnicerias.Api.Cloud;

public sealed class CloudTenantProtectionProviders
{
    private readonly ConcurrentDictionary<Guid, Lazy<IDataProtectionProvider>> _providers = new();
    public IDataProtectionProvider Get(CloudTenantSettings tenant)
    {
        ArgumentNullException.ThrowIfNull(tenant);
        return _providers.GetOrAdd(tenant.TenantId, _ => new Lazy<IDataProtectionProvider>(() =>
            DataProtectionProvider.Create(new DirectoryInfo(tenant.DataProtectionKeysPath),
                builder => builder.SetApplicationName("Carnicerias.Cloud." + tenant.TenantId)))).Value;
    }
}
