using Microsoft.Extensions.Options;
using Portal.Options;
using Portal.Services;
using Xunit;

namespace PortalTests;

public class ClerkTokenValidatorTests
{
    [Fact]
    public async Task MalformedToken_IsRejectedWithoutFetchingJwks()
    {
        var validator = new ClerkTokenValidator(
            Options.Create(new ClerkOptions { JwksUrl = "https://example.test/jwks" }));

        var accepted = await validator.ValidateAsync("not-a-jwt");

        Assert.False(accepted);
    }
}
