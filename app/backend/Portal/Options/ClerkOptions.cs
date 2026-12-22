using Microsoft.Extensions.DependencyInjection;

namespace Portal.Options;

public class ClerkOptions
{
    public const string SectionName = "Clerk";
    public string JwksUrl { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string[] AuthorizedParties { get; set; } = [];
}

public static class ClerkOptionsExtensions
{
    public static IServiceCollection AddClerkOptions(this IServiceCollection services)
    {
        services.AddOptions<ClerkOptions>()
            .BindConfiguration(ClerkOptions.SectionName)
            .Validate(options => Uri.TryCreate(options.JwksUrl, UriKind.Absolute, out var uri) &&
                (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps),
                "Clerk:JwksUrl must be an absolute HTTP(S) URL for your Clerk instance's JWKS endpoint.")
            .ValidateOnStart();
        return services;
    }
}
