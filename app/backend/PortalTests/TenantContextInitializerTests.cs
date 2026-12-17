using Portal.Middlewares;
using Portal.Services;
using Portal.Tenancy;
using Xunit;

namespace PortalTests;

public class TenantContextInitializerTests
{
    [Fact]
    public void InitializeOrganizationContextFromSession()
    {
        var organizationCtx = new OrganizationContext();
        var initializer = new TenantContextInitializer(organizationCtx);

        Assert.True(initializer.Initialize(new ClerkSession("org_valid123")));

        Assert.Equal(new OrganizationKey("clerk", "org_valid123"), organizationCtx.Key);
    }

    [Fact]
    public void RejectsSessionWithoutOrganization()
    {
        var initializer = new TenantContextInitializer(new OrganizationContext());

        Assert.False(initializer.Initialize(new ClerkSession(null)));
    }
}
