using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Portal.Options;

namespace Portal.Services;

public sealed class UploadTokenValidatorRegistrationGuard(
    IEnumerable<IUploadTokenValidator> validators,
    IHostEnvironment environment,
    IOptions<LocalAuthBypassOptions> localAuthBypassOptions) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        var bypassRegistered = validators.Any(validator => validator is LocalAuthBypassTokenValidator);
        if (bypassRegistered && (!environment.IsDevelopment() || !localAuthBypassOptions.Value.Enabled))
        {
            throw new InvalidOperationException(
                "LocalAuthBypassTokenValidator requires the Development environment and LocalAuthBypass:Enabled=true.");
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
