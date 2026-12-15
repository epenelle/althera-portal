using azure_functions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Portal.Models;
using Portal.Persistence.Models;
using Portal.Repositories;
using Portal.Services;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ApiIntegrationTests;

// TestServer supplies HTTP and MVC result serialization. The Functions runtime itself is
// not hosted here, so these mappings must follow the HttpTrigger routes in the app.
internal sealed class ApiHost : IAsyncDisposable
{
    private readonly IHost _host;
    public HttpClient Client { get; }
    public FakeBlobStorage BlobStorage { get; } = new();
    public FakeTokenValidator TokenValidator { get; } = new();

    private ApiHost(IHost host, HttpClient client, FakeBlobStorage blobStorage, FakeTokenValidator tokenValidator)
    {
        _host = host;
        Client = client;
        BlobStorage = blobStorage;
        TokenValidator = tokenValidator;
    }

    public static async Task<ApiHost> StartAsync()
    {
        var blobStorage = new FakeBlobStorage();
        var tokenValidator = new FakeTokenValidator();
        var host = await new HostBuilder().ConfigureWebHost(web => web
            .UseTestServer()
            .ConfigureServices(services =>
            {
                services.AddRouting();
                services.AddMvcCore().AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
                    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
                });
                services.AddSingleton<IPatientRepository, InMemoryPatients>();
                services.AddSingleton<IOrderRepository, InMemoryOrders>();
                services.AddSingleton<IPatientService, PatientService>();
                services.AddSingleton<IOrderService, OrderService>();
                services.AddSingleton<IBlobStorageService>(blobStorage);
                services.AddSingleton<IClerkTokenValidator>(tokenValidator);
                services.AddTransient<PatientsController>();
                services.AddTransient<OrdersController>();
                services.AddTransient<StorageController>();
            })
            .Configure(app =>
            {
                app.UseRouting();
                app.UseEndpoints(endpoints =>
                {
                    endpoints.MapPost("/api/patients", async context => await Execute(context, await context.RequestServices.GetRequiredService<PatientsController>().Run(context.Request, context.RequestAborted)));
                    endpoints.MapGet("/api/patients/{id}", async context => await Execute(context, await context.RequestServices.GetRequiredService<PatientsController>().GetPatient(context.Request, (string)context.Request.RouteValues["id"]!, context.RequestAborted)));
                    endpoints.MapGet("/api/patients", async context => await Execute(context, await context.RequestServices.GetRequiredService<PatientsController>().GetPatients(context.Request, context.RequestAborted)));
                    endpoints.MapPost("/api/orders", async context => await Execute(context, await context.RequestServices.GetRequiredService<OrdersController>().CreateOrder(context.Request, context.RequestAborted)));
                    endpoints.MapGet("/api/orders", async context => await Execute(context, await context.RequestServices.GetRequiredService<OrdersController>().GetOrders(context.Request, context.RequestAborted)));
                    endpoints.MapGet("/api/storage/upload-url", async context => await Execute(context, await context.RequestServices.GetRequiredService<StorageController>().GetUploadUrl(context.Request)));
                });
            })).StartAsync();
        return new ApiHost(host, host.GetTestClient(), blobStorage, tokenValidator);
    }

    private static Task Execute(HttpContext context, IActionResult result) =>
        result.ExecuteResultAsync(new ActionContext(context, context.GetRouteData(), new ActionDescriptor()));

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _host.StopAsync();
        _host.Dispose();
    }
}

internal sealed class InMemoryPatients : IPatientRepository
{
    private readonly List<PatientModel> _patients = [];
    public Task<PatientModel> CreateAsync(Patient patient, CancellationToken ct)
    {
        var model = patient.FromDomain();
        _patients.Add(model);
        return Task.FromResult(model);
    }
    public Task<PatientModel?> GetAsync(Guid id, CancellationToken ct) => Task.FromResult(_patients.Find(p => p.PatientId == id));
    public Task<List<PatientModel>> GetAll(CancellationToken ct) => Task.FromResult(_patients.ToList());
}

internal sealed class InMemoryOrders : IOrderRepository
{
    private readonly List<OrderModel> _orders = [];
    public Task<OrderModel> CreateAsync(Order order, CancellationToken ct)
    {
        var model = order.FromDomain(_orders.Count + 1);
        _orders.Add(model);
        return Task.FromResult(model);
    }
    public Task<List<OrderModel>> GetAllAsync(CancellationToken ct) => Task.FromResult(_orders.ToList());
}

internal sealed class FakeTokenValidator : IClerkTokenValidator
{
    public List<string> Tokens { get; } = [];
    public Task<bool> ValidateAsync(string token)
    {
        Tokens.Add(token);
        return Task.FromResult(token == "valid-test-token");
    }
}

internal sealed class FakeBlobStorage : IBlobStorageService
{
    public List<string?> Extensions { get; } = [];
    public Task<BlobUploadSasResult> GetUploadSasUrlAsync(string? extension)
    {
        Extensions.Add(extension);
        return Task.FromResult(new BlobUploadSasResult("https://example.test/upload", "https://example.test/blob", "test-blob"));
    }
}
