using Portal.Repositories;
using Portal.Services;
using Portal.Tenancy;
using MongoDB.Driver;
using Microsoft.Extensions.Options;
using Portal.Options;using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;
using Portal;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Portal.Options;using System.Text.Json;
using System.Text.Json.Serialization;

IHostBuilder builder = new HostBuilder()
    .ConfigureFunctionsWebApplication(worker => worker.UseWhen<ClinicMiddleware>(context =>
        context.FunctionDefinition.Name != "hello"
        && context.FunctionDefinition.InputBindings.Values.Any(binding => string.Equals(binding.Type, "httpTrigger", StringComparison.OrdinalIgnoreCase))))
    .ConfigureServices((context, services) =>
    {
        services.AddApplicationInsightsTelemetryWorkerService();
        services.ConfigureFunctionsApplicationInsights();
        services.AddPortal(context.HostingEnvironment, context.Configuration);
        services.AddSingleton<IMongoClient>(provider =>
            new MongoClient(provider.GetRequiredService<IOptions<MongoDBOptions>>().Value.ConnectionString));
        services.AddScoped<ClinicContext>();
        services.AddSingleton<IClerkTokenValidator>(provider =>
            provider.GetRequiredService<ClerkTokenValidator>());
        services.Configure<JsonOptions>(options =>
        {
            options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
            options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
        });
    })
    .ConfigureAppConfiguration((context, config) =>
    {
        config.AddEnvironmentVariables();
        config.AddJsonFile("local.settings.json", optional: true, reloadOnChange: true);
    });

IHost host = builder.Build();
host.Run();
