using Portal.Tenancy;

namespace Portal.Services;

public static class ScanBlobName
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".stl", ".obj",
    };

    public static bool IsAllowedExtension(string extension) =>
        extension.Length == 0 || AllowedExtensions.Contains(extension);

    public static string Create(OrganizationKey clinic, string extension) =>
        $"{Prefix(clinic)}{Guid.NewGuid():D}{extension.ToLowerInvariant()}";

    public static bool BelongsTo(string name, OrganizationKey clinic)
    {
        string prefix = Prefix(clinic);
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

    private static string Prefix(OrganizationKey clinic) => $"{clinic.OrganizationProvider}/{clinic.OrganizationId}/";
}
