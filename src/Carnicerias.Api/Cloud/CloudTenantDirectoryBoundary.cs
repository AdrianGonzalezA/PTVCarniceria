namespace Carnicerias.Api.Cloud;

public static class CloudTenantDirectoryBoundary
{
    public static bool RequiresCheck(string path)
    {
        var candidate = new PathString(path);
        return (candidate.StartsWithSegments("/api") || candidate.StartsWithSegments("/clover")) &&
            !candidate.StartsWithSegments("/api/health") &&
            !string.Equals(path.TrimEnd('/'), "/api/admin/cloud-tenant", StringComparison.OrdinalIgnoreCase);
    }
}
