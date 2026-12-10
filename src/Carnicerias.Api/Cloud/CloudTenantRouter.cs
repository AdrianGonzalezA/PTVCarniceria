using Carnicerias.Infrastructure;
using Carnicerias.PlatformAccess;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Carnicerias.Api.Cloud;

public interface ICloudTenantResolver
{
    Task<CloudTenantSettings?> ResolveAsync(string code, CancellationToken cancellationToken);
}

public sealed class CloudTenantRouter : ICloudTenantResolver
{
    private readonly CloudTenantSettings defaultTenant;
    private readonly CloudTenantRouterOptions options;
    private readonly Dictionary<CloudTenantResource, string?> connections = [];

    public CloudTenantRouter(CloudTenantSettings defaultTenant, CloudTenantRouterOptions options)
    {
        this.defaultTenant = defaultTenant; this.options = options;
        foreach (var resource in options.Resources)
        {
            try { connections[resource] = resource.ReadConnection(); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException)
            { connections[resource] = null; }
        }
        var duplicates = connections.Where(pair => pair.Value is not null).GroupBy(pair =>
        {
            var value = new NpgsqlConnectionStringBuilder(pair.Value);
            return (value.Host!.ToUpperInvariant(), value.Port, value.Database);
        }).Where(group => group.Count() > 1).SelectMany(group => group.Select(pair => pair.Key)).ToArray();
        foreach (var resource in duplicates) connections[resource] = null;
    }
    public async Task<bool> ControlIsReadyAsync(CancellationToken cancellationToken)
    {
        await using var control = new PlatformAccessDbContext(new DbContextOptionsBuilder<PlatformAccessDbContext>()
            .UseNpgsql(defaultTenant.ConnectionString).Options);
        return await control.Database.CanConnectAsync(cancellationToken) &&
            await new TenantDirectoryStore(control).FindByCodeAsync(defaultTenant.Code, cancellationToken) is not null;
    }

    public async Task<CloudTenantSettings?> ResolveAsync(string code, CancellationToken cancellationToken)
    {
        if (!CloudTenantRoute.ValidCode(code)) return null;
        // Control lookup never resolves the business request DbContext.
        await using var control = new PlatformAccessDbContext(new DbContextOptionsBuilder<PlatformAccessDbContext>()
            .UseNpgsql(defaultTenant.ConnectionString).Options);
        var entry = await new TenantDirectoryStore(control).FindByCodeAsync(code, cancellationToken);
        if (entry is null) return null;
        if (entry.Status != TenantDirectoryStatus.Ready ||
            code == defaultTenant.Code && (entry.Registration.TenantId != defaultTenant.TenantId ||
                entry.Registration.CompanyId != defaultTenant.CompanyId))
            throw new InvalidOperationException("Tenant is unavailable.");
        var resource = options.Resources.SingleOrDefault(r =>
            r.ConnectionSecretReference == entry.Registration.ConnectionSecretReference &&
            r.DataProtectionKeyReference == entry.Registration.DataProtectionKeyReference)
            ;
        if (resource is null)
        {
            if (options.DynamicResourcesDirectory is null || options.DynamicKeysDirectory is null)
                throw new InvalidOperationException("Tenant resources are unavailable.");
            return new CloudTenantDynamicResources(options.DynamicResourcesDirectory, options.DynamicKeysDirectory).Resolve(entry.Registration);
        }
        var connection = connections[resource] ?? throw new InvalidOperationException("Tenant resource is unavailable or ambiguous.");
        var tenant = resource.Bind(entry.Registration, _ => connection);
        return tenant;
    }
}
