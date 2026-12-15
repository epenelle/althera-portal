using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace ApiIntegrationTests;

[Trait("Category", "FunctionsHost")]
public class FunctionsHttpTests(FunctionsHostFixture host) : IClassFixture<FunctionsHostFixture>
{
    [Fact]
    public async Task PatientCanBeCreatedAndReadThroughTheFunctionRoutes()
    {
        var id = await CreatePatientAsync();
        var path = $"/api/patients/{id}";

        using var found = await host.Client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, found.StatusCode);
        var stored = await found.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(id, stored.GetProperty("id").GetGuid());
        Assert.Equal("Test", stored.GetProperty("firstName").GetString());
        Assert.Equal("Patient", stored.GetProperty("lastName").GetString());
    }

    [Fact]
    public async Task OrderCreationCommitsOrdersWithConsecutiveNumbers()
    {
        var patientId = await CreatePatientAsync();
        var firstId = await CreateOrderAsync(patientId);
        var secondId = await CreateOrderAsync(patientId);

        using var response = await host.Client.GetAsync("/api/orders");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var orders = await response.Content.ReadFromJsonAsync<JsonElement>();
        var savedOrders = orders.EnumerateArray().ToDictionary(order => order.GetProperty("id").GetGuid());
        Assert.Equal(2, savedOrders.Count);
        var first = savedOrders[firstId];
        var second = savedOrders[secondId];

        Assert.Equal(1, first.GetProperty("orderNumber").GetInt32());
        Assert.Equal(2, second.GetProperty("orderNumber").GetInt32());
        Assert.All(savedOrders.Values, order =>
        {
            Assert.Equal(patientId, order.GetProperty("patient").GetProperty("patientId").GetGuid());
            Assert.Equal("in_progress", order.GetProperty("status").GetString());
        });
    }

    [Fact]
    public async Task UploadRequiresAValidTokenAndItsSignedUrlWritesToBlobStorage()
    {
        const string path = "/api/storage/upload-url?extension=.stl";
        using var anonymous = await host.Client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        using var expired = await GetWithToken(path, host.CreateToken(DateTime.UtcNow.AddMinutes(-5)));
        Assert.Equal(HttpStatusCode.Unauthorized, expired.StatusCode);

        using var authorized = await GetWithToken(path, host.CreateToken());
        Assert.Equal(HttpStatusCode.OK, authorized.StatusCode);
        var response = await authorized.Content.ReadFromJsonAsync<JsonElement>();
        var name = response.GetProperty("blobName").GetString()!;
        var uploadUrl = new Uri(response.GetProperty("uploadUrl").GetString()!);
        var blob = host.Uploads.GetBlobClient(name);
        Assert.EndsWith(".stl", name);
        Assert.Equal(blob.Uri.GetLeftPart(UriPartial.Path), uploadUrl.GetLeftPart(UriPartial.Path));

        using var upload = new HttpRequestMessage(HttpMethod.Put, uploadUrl)
        {
            Content = new StringContent("test scan")
        };
        upload.Headers.Add("x-ms-blob-type", "BlockBlob");
        using var uploaded = await host.Client.SendAsync(upload);
        Assert.Equal(HttpStatusCode.Created, uploaded.StatusCode);
        var stored = await blob.DownloadContentAsync();
        Assert.Equal("test scan", stored.Value.Content.ToString());
    }

    private async Task<HttpResponseMessage> GetWithToken(string path, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await host.Client.SendAsync(request);
    }

    private async Task<Guid> CreatePatientAsync()
    {
        using var response = await host.Client.PostAsJsonAsync("/api/patients", new
        {
            firstName = "Test",
            lastName = "Patient"
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var patient = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = patient.GetProperty("id").GetGuid();
        Assert.Equal($"/api/patients/{id}", response.Headers.Location?.OriginalString);
        return id;
    }

    private async Task<Guid> CreateOrderAsync(Guid patientId)
    {
        using var response = await host.Client.PostAsJsonAsync("/api/orders", new
        {
            patientId,
            limb = "leg",
            side = "left",
            orthoseModelId = "test-model"
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = order.GetProperty("id").GetGuid();
        Assert.Equal($"/api/orders/{id}", response.Headers.Location?.OriginalString);
        return id;
    }
}
