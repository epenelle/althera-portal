using Microsoft.Extensions.DependencyInjection;
using Portal.Options;
using Portal.Repositories;
using Portal.Services;

namespace Portal;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddPortal(this IServiceCollection services)
    {
        services.AddHttpClient();
        services.AddClerkOptions();
        services.AddOptions<MongoDBOptions>().BindConfiguration("MongoDB");
        services.AddOptions<AzureBlobStorageOptions>().BindConfiguration("BlobStorage");
        services.AddSingleton<IPatientRepository, MongoPatientRepository>();
        services.AddSingleton<IPatientService, PatientService>();
        services.AddSingleton<IOrderService, OrderService>();
        services.AddSingleton<IOrderRepository, MongoOrderRepository>();
        services.AddSingleton<IBlobStorageService, BlobStorageService>();
        services.AddSingleton<IClerkTokenValidator, ClerkTokenValidator>();
        return services;
    }
}
