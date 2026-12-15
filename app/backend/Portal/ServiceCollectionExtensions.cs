using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Portal.Options;
using Portal.Repositories;
using Portal.Services;

namespace Portal;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddPortal(
        this IServiceCollection services,
        IHostEnvironment? environment = null,
        IConfiguration? configuration = null)
    {
        services.AddHttpClient();
        services.AddOptions<LocalAuthBypassOptions>()
            .BindConfiguration(LocalAuthBypassOptions.SectionName)
            .Validate(options => !options.Enabled || environment?.IsDevelopment() == true,
                "Local auth bypass is only allowed in Development.")
            .ValidateOnStart();
        var localAuthBypassEnabled = environment?.IsDevelopment() == true &&
            configuration?.GetValue<bool>($"{LocalAuthBypassOptions.SectionName}:Enabled") == true;
        if (localAuthBypassEnabled)
        {
            services.AddSingleton<IUploadTokenValidator, LocalAuthBypassTokenValidator>();
        }
        else
        {
            services.AddClerkOptions();
            services.AddSingleton<IUploadTokenValidator, ClerkTokenValidator>();
        }
        services.AddHostedService<UploadTokenValidatorRegistrationGuard>();
        services.AddOptions<MongoDBOptions>().BindConfiguration("MongoDB");
        services.AddOptions<AzureBlobStorageOptions>().BindConfiguration("BlobStorage");
        services.AddSingleton<IPatientRepository, MongoPatientRepository>();
        services.AddSingleton<IPatientService, PatientService>();
        services.AddSingleton<IOrderService, OrderService>();
        services.AddSingleton<IOrderRepository, MongoOrderRepository>();
        services.AddSingleton<IBlobStorageService, BlobStorageService>();
        return services;
    }
}
