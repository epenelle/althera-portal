using Portal;
using Portal.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Xunit;

namespace PortalTests;

public class ClerkOptionsStartupTests
{
    [Theory]
    [InlineData("https://<your-clerk-domain>/.well-known/jwks.json")]
    [InlineData("")]
    [InlineData("ftp://example.com/.well-known/jwks.json")]
    public async Task InvalidJwksUrl_PreventsHostStart(string url)
    {
        using var host = CreateHost(url);

        var error = await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());

        Assert.Contains("Clerk:JwksUrl", error.Message);
    }

    [Fact]
    public async Task ValidJwksUrl_AllowsHostStart()
    {
        using var host = CreateHost("https://example.com/.well-known/jwks.json");

        await host.StartAsync();
        Assert.IsType<ClerkTokenValidator>(host.Services.GetRequiredService<IUploadTokenValidator>());
        await host.StopAsync();
    }

    [Fact]
    public async Task LocalBypass_AllowsHostStartWithoutClerkJwksUrlInDevelopment()
    {
        using var host = CreateHost("", localAuthBypassEnabled: true);

        await host.StartAsync();
        Assert.IsType<LocalAuthBypassTokenValidator>(host.Services.GetRequiredService<IUploadTokenValidator>());
        await host.StopAsync();
    }

    [Fact]
    public async Task LocalBypassValidator_RegisteredOutsideDevelopment_PreventsHostStart()
    {
        using var host = CreateHost(
            "https://example.com/.well-known/jwks.json",
            registerLocalBypassValidator: true);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => host.StartAsync());

        Assert.Contains("requires the Development environment and LocalAuthBypass:Enabled=true", error.Message);
    }

    [Fact]
    public async Task LocalBypassEnabledOutsideDevelopment_PreventsHostStart()
    {
        using var host = CreateHost(
            "https://example.com/.well-known/jwks.json",
            localAuthBypassEnabled: true,
            environmentName: Environments.Production);

        var error = await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());

        Assert.Contains("Local auth bypass is only allowed in Development", error.Message);
    }

    private static IHost CreateHost(
        string url,
        bool localAuthBypassEnabled = false,
        bool registerLocalBypassValidator = false,
        string? environmentName = null)
    {
        var builder = new HostBuilder()
            .ConfigureAppConfiguration(config => config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Clerk:JwksUrl"] = url,
                ["LocalAuthBypass:Enabled"] = localAuthBypassEnabled.ToString(),
            }))
            .ConfigureServices((context, services) =>
            {
                services.AddPortal(context.HostingEnvironment, context.Configuration);
                // This startup test exercises configuration validation, not token validation.
                services.AddSingleton<IClerkTokenValidator, StubClerkTokenValidator>();
                if (registerLocalBypassValidator)
                {
                    services.AddSingleton<IUploadTokenValidator, LocalAuthBypassTokenValidator>();
                }
            });

        if (environmentName is not null)
        {
            builder.UseEnvironment(environmentName);
        }
        else if (localAuthBypassEnabled)
        {
            builder.UseEnvironment(Environments.Development);
        }

        return builder.Build();
    }

    private sealed class StubClerkTokenValidator : IClerkTokenValidator
    {
        public Task<ClerkSession?> ValidateAsync(string token, CancellationToken cancellationToken)
        {
            return Task.FromResult<ClerkSession?>(null);
        }
    }

}
