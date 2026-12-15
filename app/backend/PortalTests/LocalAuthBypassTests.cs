using Portal.Services;
using Xunit;

namespace PortalTests;

public class LocalAuthBypassTests
{
    [Fact]
    public async Task NoToken_IsAcceptedBecauseClerkAuthIsBypassed()
    {
        var validator = new LocalAuthBypassTokenValidator();

        var accepted = await validator.ValidateAsync(null);

        Assert.True(accepted);
    }
}
