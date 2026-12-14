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
        Assert.IsType<ClerkTokenValidator>(host.Services.GetRequiredService<IClerkTokenValidator>());
        await host.StopAsync();
    }

    private static IHost CreateHost(string url)
    {
        return new HostBuilder()
        .ConfigureAppConfiguration(config => config.AddInMemoryCollection(
            new Dictionary<string, string?> { ["Clerk:JwksUrl"] = url }))
        .ConfigureServices(services => services.AddPortal())
        .Build();
    }

}
