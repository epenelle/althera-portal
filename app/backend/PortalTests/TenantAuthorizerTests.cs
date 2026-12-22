using System.Net.Http.Headers;
using Portal.Middlewares;
using Portal.Services;
using Xunit;

namespace PortalTests;

public class TenantAuthorizerTests
{
    [Theory]
    [InlineData("Basic", "token")]
    public async Task RejectsNonBearerCredentials(string scheme, string parameter)
    {
        var validator = new StubClerkTokenValidator(new ClerkSession("org_valid123"));
        var authorizer = new TenantAuthorizer(validator);
        var authorization = new AuthenticationHeaderValue(scheme, parameter);

        var result = await authorizer.AuthorizeAsync(authorization, CancellationToken.None);

        Assert.Null(result.Session);
        Assert.Equal(0, validator.CallCount);
    }

    [Fact]
    public async Task RejectsBearerWithoutToken()
    {
        var validator = new StubClerkTokenValidator(new ClerkSession("org_valid123"));
        var authorizer = new TenantAuthorizer(validator);

        var result = await authorizer.AuthorizeAsync(new AuthenticationHeaderValue("Bearer"), CancellationToken.None);

        Assert.Null(result.Session);
        Assert.Equal(0, validator.CallCount);
    }

    [Fact]
    public async Task ReturnsUnauthorizedWhenTokenIsInvalid()
    {
        // null simulates an invalid token scenario
        var authorizer = new TenantAuthorizer(new StubClerkTokenValidator(null));

        var result = await authorizer.AuthorizeAsync(new AuthenticationHeaderValue("Bearer", "invalid"), CancellationToken.None);

        Assert.Null(result.Session);
    }

    [Fact]
    public async Task ReturnsValidatedOrganization()
    {
        var session = new ClerkSession("org_valid123");
        var authorizer = new TenantAuthorizer(new StubClerkTokenValidator(session));

        var result = await authorizer.AuthorizeAsync(new AuthenticationHeaderValue("Bearer", "valid"), CancellationToken.None);

        Assert.Equal(session, result.Session);
    }

    private sealed class StubClerkTokenValidator(ClerkSession? session) : IClerkTokenValidator
    {
        public int CallCount { get; private set; }

        public Task<ClerkSession?> ValidateAsync(string token, CancellationToken cancellationToken)
        {
            CallCount++;
            return Task.FromResult(session);
        }
    }
}
