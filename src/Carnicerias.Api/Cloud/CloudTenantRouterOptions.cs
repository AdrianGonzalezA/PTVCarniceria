using System.Text.Json;

namespace Carnicerias.Api.Cloud;

public sealed record CloudTenantRouterOptions(IReadOnlyList<CloudTenantResource> Resources)
{
    public string? DynamicResourcesDirectory { get; init; }
    public string? DynamicKeysDirectory { get; init; }
    public static CloudTenantRouterOptions? FromConfiguration(IConfiguration configuration,
        CloudTenantSettings? defaultTenant, Func<string, string>? readFile = null)
    {
        if (!configuration.GetValue<bool>("CloudTenant:RoutingEnabled")) return null;
        if (defaultTenant is not { DirectoryEnabled: true })
            throw new InvalidOperationException("Tenant routing requires an explicit default and directory.");
        var file = configuration["CloudTenant:ResourcesFile"];
        if (string.IsNullOrEmpty(file) || !Path.IsPathFullyQualified(file))
            throw new InvalidOperationException("Tenant resource allowlist is required.");
        var text = (readFile ?? File.ReadAllText)(file);
        if (text.Length > 65536) throw new InvalidOperationException("Tenant allowlist is too large.");
        var resources = JsonSerializer.Deserialize<CloudTenantResource[]>(text, JsonSerializerOptions.Web);
        if (resources is null || resources.Length is < 1 or > 100 || resources.Any(r => r is null) ||
            resources.Select(r => r.ConnectionSecretReference).Distinct(StringComparer.Ordinal).Count() != resources.Length ||
            resources.Select(r => r.DataProtectionKeyReference).Distinct(StringComparer.Ordinal).Count() != resources.Length ||
            resources.Any(r => !Path.IsPathFullyQualified(r.DataProtectionKeysPath) || !Path.IsPathFullyQualified(r.ConnectionStringFile)) ||
            resources.Select(r => Path.GetFullPath(r.DataProtectionKeysPath)).Distinct(StringComparer.OrdinalIgnoreCase).Count() != resources.Length)
            throw new InvalidOperationException("Tenant resource allowlist is ambiguous.");
        var dynamicDirectory = configuration["CloudTenant:DynamicResourcesDirectory"];
        var dynamicKeys = configuration["CloudTenant:DynamicKeysDirectory"];
        if (dynamicDirectory is not null && (!Path.IsPathFullyQualified(dynamicDirectory) ||
            dynamicKeys is null || !Path.IsPathFullyQualified(dynamicKeys)))
            throw new InvalidOperationException("Dynamic tenant roots must be explicit.");
        return new(resources) { DynamicResourcesDirectory = dynamicDirectory, DynamicKeysDirectory = dynamicKeys };
    }

    public override string ToString() => nameof(CloudTenantRouterOptions);
}
