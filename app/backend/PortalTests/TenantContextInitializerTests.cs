using Portal.Middlewares;
using Portal.Services;
using Portal.Tenancy;
using Xunit;

namespace PortalTests;

public class TenantContextInitializerTests
{
    [Fact]
    public void InitializesClinicContextFromSessionOrganization()
    {
        var clinicContext = new OrganizationContext();
        var initializer = new TenantContextInitializer(clinicContext);

        Assert.True(initializer.Initialize(new ClerkSession("org_valid123")));

        Assert.Equal(new OrganizationKey("clerk", "org_valid123"), clinicContext.Key);
    }

    [Fact]
    public void RejectsSessionWithoutOrganization()
    {
        var initializer = new TenantContextInitializer(new OrganizationContext());

        Assert.False(initializer.Initialize(new ClerkSession(null)));
    }
}
