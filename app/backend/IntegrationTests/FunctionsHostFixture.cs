using Azure.Storage.Blobs;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.IdentityModel.Tokens;
using MongoDB.Driver;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Security.Claims;
using System.Security.Cryptography;
using Xunit;

namespace IntegrationTests;

public sealed class FunctionsHostFixture : IAsyncLifetime
{
    private const string StorageConnection = "UseDevelopmentStorage=true";
    private const string MongoConnection = "mongodb://127.0.0.1:27017/?replicaSet=rs0&serverSelectionTimeoutMS=5000";
    private readonly string _id = Guid.NewGuid().ToString("N");
    private readonly MongoClient _mongo = new(MongoConnection);
    private readonly RSA _signingKey = RSA.Create(2048);
    private readonly ConcurrentQueue<string> _hostOutput = new();
    private WebApplication? _jwks;
    private Process? _functions;
    private HttpClient? _client;
    private bool _containerCreated;
    private bool _disposed;

    private string DatabaseName => $"althera_test_{_id}";
    public HttpClient Client => _client!;
    public BlobContainerClient Uploads { get; }

    public FunctionsHostFixture()
    {
        Uploads = new BlobServiceClient(StorageConnection).GetBlobContainerClient($"test-{_id}");
    }

    public async Task InitializeAsync()
    {
        string? appDirectory = Environment.GetEnvironmentVariable("FUNCTIONS_TEST_APP_DIR");
        if (string.IsNullOrEmpty(appDirectory) || !File.Exists(Path.Combine(appDirectory, "functions.metadata")))
        {
            throw new InvalidOperationException("Run scripts/test-functions-host.sh to publish and test the Functions app.");
        }

        if (File.Exists(Path.Combine(appDirectory, "local.settings.json")))
        {
            throw new InvalidOperationException("Use a clean publish directory without local.settings.json.");
        }

        try
        {
            await Uploads.CreateAsync();
            _containerCreated = true;
            string jwksUrl = await StartJwksAsync();
            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();

            _client = new HttpClient
            {
                BaseAddress = new Uri($"http://127.0.0.1:{port}"),
                Timeout = TimeSpan.FromSeconds(15)
            };
            _client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer", CreateToken());
            StartFunctions(appDirectory, port, jwksUrl);
            await WaitUntilRunningAsync();
        }
        catch
        {
            await DisposeAsync();
            throw;
        }
    }

    public string CreateToken(DateTime? expiredAt = null)
    {
        var token = new JwtSecurityToken(
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, "integration-test-user"),
                new Claim("sid", "integration-test-session"),
                new Claim("org_id", "integration-test-org"),
            ],
            expires: expiredAt ?? DateTime.UtcNow.AddMinutes(5),
            signingCredentials: new SigningCredentials(
                new RsaSecurityKey(_signingKey) { KeyId = "integration-test" }, SecurityAlgorithms.RsaSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private async Task<string> StartJwksAsync()
    {
        var key = _signingKey.ExportParameters(false);
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        _jwks = builder.Build();
        _jwks.MapGet("/.well-known/jwks.json", () => Results.Json(new
        {
            keys = new[]
            {
                new
                {
                    kty = "RSA", use = "sig", alg = "RS256", kid = "integration-test",
                    n = Base64UrlEncoder.Encode(key.Modulus),
                    e = Base64UrlEncoder.Encode(key.Exponent)
                }
            }
        }));
        await _jwks.StartAsync();
        return _jwks.Urls.Single() + "/.well-known/jwks.json";
    }

    private void StartFunctions(string appDirectory, int port, string jwksUrl)
    {
        var start = new ProcessStartInfo
        {
            FileName = "func",
            WorkingDirectory = appDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        foreach (string? argument in new[] { "start", "--no-build", "--port", port.ToString(), "--timeout", "60" })
        {
            start.ArgumentList.Add(argument);
        }

        // Forward runtime settings only. In particular, exclude developer credentials and app settings.
        start.Environment.Clear();
        foreach (string? name in new[] { "PATH", "HOME", "SystemRoot", "TMPDIR", "TEMP", "TMP", "DOTNET_ROOT", "DOTNET_CLI_HOME" })
        {
            if (Environment.GetEnvironmentVariable(name) is { } value)
            {
                start.Environment[name] = value;
            }
        }
        
        start.Environment["FUNCTIONS_WORKER_RUNTIME"] = "dotnet-isolated";
        start.Environment["FUNCTIONS_CORE_TOOLS_TELEMETRY_OPTOUT"] = "1";
        start.Environment["AzureWebJobsStorage"] = StorageConnection;
        start.Environment["AzureWebJobsSecretStorageType"] = "files";
        start.Environment["AzureFunctionsWebHost__hostid"] = "test-" + _id[..24];
        start.Environment["LocalAuthBypass__Enabled"] = "false";
        start.Environment["Clerk__JwksUrl"] = jwksUrl;
        start.Environment["MongoDB__ConnectionString"] = MongoConnection;
        start.Environment["MongoDB__DatabaseName"] = DatabaseName;
        start.Environment["MongoDB__PatientsCollection"] = "patients";
        start.Environment["MongoDB__OrdersCollection"] = "orders";
        start.Environment["BlobStorage__ConnectionString"] = StorageConnection;
        start.Environment["BlobStorage__ContainerName"] = Uploads.Name;

        var functions = Process.Start(start) ?? throw new InvalidOperationException("Could not start Azure Functions Core Tools.");
        _functions = functions;
        functions.OutputDataReceived += (_, line) => CaptureOutput(line.Data);
        functions.ErrorDataReceived += (_, line) => CaptureOutput(line.Data);
        functions.BeginOutputReadLine();
        functions.BeginErrorReadLine();
    }

    private void CaptureOutput(string? line)
    {
        if (line is null)
        {
            return;
        }

        _hostOutput.Enqueue(line);
        if (_hostOutput.Count > 150)
        {
            _hostOutput.TryDequeue(out _);
        }
    }

    private async Task WaitUntilRunningAsync()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        try
        {
            while (!_functions!.HasExited)
            {
                try
                {
                    using var response = await Client.GetAsync("/admin/host/status", deadline.Token);
                    if (response.IsSuccessStatusCode &&
                        (await response.Content.ReadFromJsonAsync<HostStatus>(deadline.Token))?.State == "Running")
                    {
                        return;
                    }
                }
                catch (HttpRequestException)
                {
                    // The host may not be listening yet.
                }
                
                await Task.Delay(250, deadline.Token);
            }
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested)
        {
            // Include Core Tools output in the startup failure below.
        }

        throw new InvalidOperationException("The Functions host did not reach Running." +
            Environment.NewLine + string.Join(Environment.NewLine, _hostOutput));
    }

    public async Task DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _client?.Dispose();
        try
        {
            if (_functions is { } functions)
            {
                if (!functions.HasExited)
                {
                    functions.Kill(entireProcessTree: true);
                }

                await functions.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(10));
                functions.Dispose();
            }
        }
        finally
        {
            _signingKey.Dispose();
            if (_jwks is not null)
            {
                await _jwks.DisposeAsync();
            }

            if (_containerCreated)
            {
                using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                try
                {
                    await _mongo.DropDatabaseAsync(DatabaseName, cleanup.Token);
                }
                finally
                {
                    await Uploads.DeleteIfExistsAsync(cancellationToken: cleanup.Token);
                }
            }
        }
    }

    private sealed record HostStatus(string State);
}
