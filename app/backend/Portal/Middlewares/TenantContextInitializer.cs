using Portal.Services;
using Portal.Tenancy;

namespace Portal.Middlewares;

public sealed class TenantContextInitializer(OrganizationContext clinicContext)
{
    public bool Initialize(ClerkSession session)
    {
        if (session.OrganizationId is not { } organizationId)
        {
            return false;
        }

        // Only clerk is supported right now.
        clinicContext.Initialize(organizationId);
        return true;
    }
}
