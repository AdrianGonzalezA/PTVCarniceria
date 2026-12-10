namespace Carnicerias.Api.Cloud;

public sealed record CloudTenantRoute(bool IsExplicit, bool IsValid, string? Code, string PathBase, string RemainingPath)
{
    public static CloudTenantRoute Parse(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (!path.StartsWith("/tenants", StringComparison.OrdinalIgnoreCase))
            return new(false, true, null, "", path);
        var parts = path.Split('/', 4);
        if (parts.Length != 4 || parts[1] != "tenants" || !ValidCode(parts[2]) ||
            !(parts[3] == "api" || parts[3].StartsWith("api/", StringComparison.Ordinal) ||
              parts[3] == "clover" || parts[3].StartsWith("clover/", StringComparison.Ordinal)))
            return new(true, false, null, "", "");
        return new(true, true, parts[2], "/tenants/" + parts[2], "/" + parts[3]);
    }

    public static string CookiePath(PathString pathBase) => pathBase.Add("/api").Value!;

    public static bool ValidCode(string code) => code.Length is >= 2 and <= 40 && code[0] != '-' && code[^1] != '-' &&
        code.All(c => char.IsAsciiLetterUpper(c) || char.IsAsciiDigit(c) || c == '-');
}
