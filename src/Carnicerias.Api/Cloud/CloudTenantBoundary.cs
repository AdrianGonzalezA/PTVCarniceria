namespace Carnicerias.Api.Cloud;

public static class CloudTenantBoundary
{
    // External integrations are unavailable in the fictitious cloud lab, even if someone uploads credentials.
    public static bool AllowsLabRequest(string method, string path)
        => AllowsRequest(method, path, integrationsEnabled: false);

    public static bool AllowsRequest(string method, string path, bool integrationsEnabled)
    {
        if (path.StartsWith("/api/manufacturer", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/api/central", StringComparison.OrdinalIgnoreCase))
            return false;
        if (integrationsEnabled) return true;
        if (
            path.Contains("arca", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("mercado-pago", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("clover", StringComparison.OrdinalIgnoreCase))
            return false;
        return !HttpMethods.IsPost(method) ||
            !(path.TrimEnd('/').EndsWith("/fiscal-document", StringComparison.OrdinalIgnoreCase) ||
              path.TrimEnd('/').EndsWith("/credit-note", StringComparison.OrdinalIgnoreCase));
    }
}
