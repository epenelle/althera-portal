namespace Portal.Tenancy;

public sealed record ClinicKey(string OrganizationProvider, string OrganizationId);

// One instance per function invocation.
public sealed class ClinicContext
{
    private ClinicKey? _key;

    public ClinicKey Key => _key
        ?? throw new InvalidOperationException("A verified clinic is required.");

    public void Initialize(string organizationProvider, string organizationId)
    {
        if (string.IsNullOrEmpty(organizationProvider)
            || !organizationProvider.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-'))
        {
            throw new ArgumentException("Invalid organization provider.", nameof(organizationProvider));
        }

        if (!IsOrganizationId(organizationId))
        {
            throw new ArgumentException("Invalid Clerk organization ID.", nameof(organizationId));
        }

        if (_key is not null)
        {
            throw new InvalidOperationException("The clinic context has already been initialized.");
        }

        _key = new ClinicKey(organizationProvider, organizationId);
    }

    public static bool IsOrganizationId(string? value) =>
        value is { Length: > 4 and <= 128 }
        && value.StartsWith("org_", StringComparison.Ordinal)
        && value[4..].All(char.IsAsciiLetterOrDigit);
}
