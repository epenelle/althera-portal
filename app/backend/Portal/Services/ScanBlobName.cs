using Portal.Tenancy;

namespace Portal.Services;

public static class ScanBlobName
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".stl", ".obj",
    };

    public static bool IsAllowedExtension(string extension)
    {
        return extension.Length == 0 || AllowedExtensions.Contains(extension);
    }

    public static string Create(OrganizationKey organizationCtx, string extension)
    {
        return $"{Prefix(organizationCtx)}{Guid.NewGuid():D}{extension.ToLowerInvariant()}";
    }

    public static bool BelongsTo(string name, OrganizationKey organizationKey)
    {
        string prefix = Prefix(organizationKey);
        if (!name.StartsWith(prefix, StringComparison.Ordinal))
        {
            return false;
        }

        string fileName = name[prefix.Length..];
        int extensionStart = fileName.IndexOf('.');
        string id = extensionStart < 0 ? fileName : fileName[..extensionStart];
        string extension = extensionStart < 0 ? string.Empty : fileName[extensionStart..];
        return Guid.TryParseExact(id, "D", out Guid guid)
            && id == guid.ToString("D")
            && IsAllowedExtension(extension)
            && extension == extension.ToLowerInvariant();
    }

    private static string Prefix(OrganizationKey organizationKey) => $"{organizationKey.OrganizationProvider}/{organizationKey.OrganizationId}/";
}
