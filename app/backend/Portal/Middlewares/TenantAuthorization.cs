using System.Net.Http.Headers;
using Portal.Services;

namespace Portal.Middlewares;

public sealed record TenantAuthorizationResult(ClerkSession? Session = null);

public sealed class TenantAuthorizer(IClerkTokenValidator validator)
{
    public async Task<TenantAuthorizationResult> AuthorizeAsync(
        AuthenticationHeaderValue authorization,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(authorization.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrWhiteSpace(authorization.Parameter))
        {
            return new();
        }

        var session = await validator.ValidateAsync(authorization.Parameter, cancellationToken);
        if (session is null)
        {
            return new();
        }

        return new(session);
    }
}
