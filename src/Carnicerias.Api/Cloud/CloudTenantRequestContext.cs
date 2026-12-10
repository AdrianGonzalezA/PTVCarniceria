namespace Carnicerias.Api.Cloud;

/// <summary>Request-local, write-once binding; never a process-wide mutable current tenant.</summary>
public sealed class CloudTenantRequestContext
{
    private CloudTenantSettings? _tenant;
    public bool IsBound => _tenant is not null;
    public CloudTenantSettings Tenant => _tenant ?? throw new InvalidOperationException("Cloud tenant request is not bound.");
    public void Bind(CloudTenantSettings tenant)
    {
        ArgumentNullException.ThrowIfNull(tenant);
        if (_tenant is not null) throw new InvalidOperationException("Cloud tenant request is already bound.");
        _tenant = tenant;
    }
}
