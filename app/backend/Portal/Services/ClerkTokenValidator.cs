using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Portal.Options;
using System.IdentityModel.Tokens.Jwt;

namespace Portal.Services;

public interface IUploadTokenValidator
{
    Task<bool> ValidateAsync(string? token);
}

public class ClerkTokenValidator(
    IHttpClientFactory httpClientFactory,
    IOptions<ClerkOptions> options) : IUploadTokenValidator
{
    private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
    private readonly string _jwksUrl = options.Value.JwksUrl;

    public async Task<bool> ValidateAsync(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        try
        {
            var handler = new JwtSecurityTokenHandler();
            // Reject malformed bearer input without making an outbound JWKS request.
            if (!handler.CanReadToken(token))
            {
                return false;
            }

            var client = _httpClientFactory.CreateClient();
            var jwksJson = await client.GetStringAsync(_jwksUrl);
            var signingKeys = new JsonWebKeySet(jwksJson).GetSigningKeys();

            handler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKeys = signingKeys,
                ValidateLifetime = true,
                ValidateIssuer = false,
                ValidateAudience = false,
                ClockSkew = TimeSpan.FromSeconds(30),
            }, out _);

            return true;
        }
        catch (SecurityTokenException)
        {
            return false;
        }
    }
}
