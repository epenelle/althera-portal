using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Portal.Options;
using Portal.Repositories;
using Portal.Services;
using Portal.Tenancy;
using Portal.Middlewares;
using MongoDB.Driver;

namespace Portal;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddPortal(
        this IServiceCollection services,
        IHostEnvironment? environment = null,
        IConfiguration? configuration = null)
    {
        services.AddHttpClient();
        services.AddScoped<OrganizationContext>();
        services.AddScoped<TenantContextInitializer>();
        services.AddSingleton<TenantAuthorizer>();
        services.AddOptions<LocalAuthBypassOptions>()
            .BindConfiguration(LocalAuthBypassOptions.SectionName)
            .Validate(options => !options.Enabled || environment?.IsDevelopment() == true,
                "Local auth bypass is only allowed in Development.")
            .ValidateOnStart();
        bool localAuthBypassEnabled = environment?.IsDevelopment() == true &&
            configuration?.GetValue<bool>($"{LocalAuthBypassOptions.SectionName}:Enabled") == true;
        if (localAuthBypassEnabled)
        {
            services.AddSingleton<IUploadTokenValidator, LocalAuthBypassTokenValidator>();
        }
        else
        {
            services.AddClerkOptions();
            services.AddSingleton<ClerkTokenValidator>();
            services.AddSingleton<IUploadTokenValidator>(provider => provider.GetRequiredService<ClerkTokenValidator>());
            services.AddSingleton<IClerkTokenValidator>(provider => provider.GetRequiredService<ClerkTokenValidator>());
        }
        services.AddHostedService<UploadTokenValidatorRegistrationGuard>();
        services.AddOptions<MongoDBOptions>().BindConfiguration("MongoDB");
        services.AddSingleton<IMongoClient>(provider =>
            new MongoClient(provider.GetRequiredService<IOptions<MongoDBOptions>>().Value.ConnectionString));
        services.AddOptions<AzureBlobStorageOptions>().BindConfiguration("BlobStorage");
        services.AddScoped<IPatientRepository, MongoPatientRepository>();
        services.AddScoped<IPatientService, PatientService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IOrderRepository, MongoOrderRepository>();
        services.AddScoped<IBlobStorageService, BlobStorageService>();
        return services;
    }
}
