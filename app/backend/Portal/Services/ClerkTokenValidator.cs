using Microsoft.Extensions.Options;
using Portal.Options;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Tokens;
using Microsoft.IdentityModel.JsonWebTokens;
using System.Text.Json;

namespace Portal.Services;

public interface IUploadTokenValidator
{
    Task<bool> ValidateAsync(string? token);
}

public sealed record ClerkSession(string? OrganizationId);

public interface IClerkTokenValidator
{
    /// <summary>
    /// Validates the specified token and returns the associated Clerk session if valid, otherwise null.
    /// </summary>
    /// <param name="token">The token to validate.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The associated Clerk session if the token is valid, otherwise null.</returns>
    Task<ClerkSession?> ValidateAsync(string token, CancellationToken cancellationToken);
}

public sealed class ClerkTokenValidator : IClerkTokenValidator, IUploadTokenValidator
{
    private readonly ClerkOptions _options;
    private readonly ConfigurationManager<JsonWebKeySet> _signingKeys;
    private readonly JsonWebTokenHandler _handler = new() { MapInboundClaims = false };

    public ClerkTokenValidator(IOptions<ClerkOptions> options)
    {
        _options = options.Value;
        var jwksUrl = _options.JwksUrl ?? $"{_options.Issuer.TrimEnd('/')}/.well-known/jwks.json";
        _signingKeys = new ConfigurationManager<JsonWebKeySet>(jwksUrl, new JwksRetriever());
    }

    public async Task<bool> ValidateAsync(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        try { return await ValidateSessionAsync(token, CancellationToken.None) is not null; }
        catch (Exception) { return false; }
    }

    public Task<ClerkSession?> ValidateAsync(string token, CancellationToken cancellationToken)
    {
        return ValidateSessionAsync(token, cancellationToken);
    }

    private async Task<ClerkSession?> ValidateSessionAsync(string token, CancellationToken cancellationToken)
    {
        if (!_handler.CanReadToken(token))
        {
            return null;
        }

        var keys = await _signingKeys.GetConfigurationAsync(cancellationToken);
        var validation = await _handler.ValidateTokenAsync(token, new TokenValidationParameters
        {
            RequireSignedTokens = true,
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
            ValidateIssuerSigningKey = true,
            IssuerSigningKeys = keys.GetSigningKeys(),
            ValidateIssuer = !string.IsNullOrWhiteSpace(_options.Issuer),
            ValidIssuer = string.IsNullOrWhiteSpace(_options.Issuer) ? null : _options.Issuer,
            // Clerk session tokens use azp to identify the originating application.
            ValidateAudience = false,
            ValidateLifetime = true,
            RequireExpirationTime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
        });

        if (!validation.IsValid)
        {
            if (validation.Exception is SecurityTokenSignatureKeyNotFoundException)
            {
                // ConfigurationManager throttles key refreshes and refreshes in the background.
                _signingKeys.RequestRefresh();
            }

            return null;
        }

        var jwt = (JsonWebToken)validation.SecurityToken;
        using var document = JsonDocument.Parse(Base64UrlEncoder.DecodeBytes(jwt.EncodedPayload));
        var claims = document.RootElement;

        if (string.IsNullOrWhiteSpace(jwt.Subject)
            || string.IsNullOrWhiteSpace(ReadString(claims, "sid"))
            || (_options.AuthorizedParties.Length > 0 && !_options.AuthorizedParties.Contains(ReadString(claims, "azp"), StringComparer.Ordinal)))
        {
            return null;
        }

        if (claims.TryGetProperty("sts", out var status)
            && (status.ValueKind != JsonValueKind.String || status.GetString() != "active"))
        {
            return new ClerkSession(null);
        }

        string? organizationId = ReadOrganizationId(claims);
        return new ClerkSession(organizationId);
    }

    private static string? ReadOrganizationId(JsonElement claims)
    {
        // Clerk v1 uses org_id. Clerk v2 stores the active organization in o.id.
        if (!claims.TryGetProperty("v", out var version))
        {
            return ReadString(claims, "org_id");
        }

        return version.ValueKind == JsonValueKind.Number && version.TryGetInt32(out int number)
            ? number switch
            {
                1 => ReadString(claims, "org_id"),
                2 when claims.TryGetProperty("o", out var organization) && organization.ValueKind == JsonValueKind.Object => ReadString(organization, "id"),
                _ => null,
            }
            : null;
    }

    private static string? ReadString(JsonElement claims, string name)
    {
        return claims.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
    }

    private sealed class JwksRetriever : IConfigurationRetriever<JsonWebKeySet>
    {
        public async Task<JsonWebKeySet> GetConfigurationAsync(
            string address, IDocumentRetriever retriever, CancellationToken cancellationToken)
        {
            string document = await retriever.GetDocumentAsync(address, cancellationToken);
            return new JsonWebKeySet(document);
        }
    }
}
