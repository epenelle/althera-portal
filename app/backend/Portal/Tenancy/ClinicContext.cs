namespace Portal.Tenancy;

public sealed record ClinicKey(string OrganizationProvider, string OrganizationId);

// One instance per function invocation.
public sealed class ClinicContext
{
    private ClinicKey? _key;

    public ClinicKey Key => _key ?? throw new InvalidOperationException("Clinic context has not been initialized.");

    public void Initialize(string organizationId)
    {
        if (string.IsNullOrWhiteSpace(organizationId))
        {
            throw new ArgumentException("Invalid organization ID", nameof(organizationId));
        }

        if (_key is not null)
        {
            throw new InvalidOperationException("The clinic context has already been initialized.");
        }

        // Only clerk is supported right now.
        _key = new ClinicKey("clerk", organizationId);
    }
}
