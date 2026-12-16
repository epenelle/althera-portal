namespace Portal.Tenancy;

public sealed record OrganizationKey(string OrganizationProvider, string OrganizationId);

// One instance per function invocation.
public sealed class OrganizationContext
{
    private OrganizationKey? _key;

    public OrganizationKey Key => _key ?? throw new InvalidOperationException("Organization context has not been initialized.");

    public void Initialize(string organizationId)
    {
        if (string.IsNullOrWhiteSpace(organizationId))
        {
            throw new ArgumentException("Invalid organization ID", nameof(organizationId));
        }

        if (_key is not null)
        {
            throw new InvalidOperationException("The organization context has already been initialized.");
        }

        // Only clerk is supported right now.
        _key = new OrganizationKey("clerk", organizationId);
    }
}
