using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Xunit;

namespace ApiIntegrationTests;

public class ApiTests
{
    [Fact]
    public async Task PatientAndOrder_CanBeCreatedAndRetrievedOverHttp()
    {
        await using var api = await ApiHost.StartAsync();
        var patientResponse = await api.Client.PostAsJsonAsync("/api/patients", new { firstName = "Test", lastName = "Patient" });
        Assert.Equal(HttpStatusCode.Created, patientResponse.StatusCode);
        var patient = await patientResponse.Content.ReadFromJsonAsync<JsonElement>();
        var patientId = patient.GetProperty("id").GetGuid();
        Assert.Equal($"/api/patients/{patientId}", patientResponse.Headers.Location?.OriginalString);

        var getPatient = await api.Client.GetFromJsonAsync<JsonElement>($"/api/patients/{patientId}");
        Assert.Equal("Test", getPatient.GetProperty("firstName").GetString());
        var patients = await api.Client.GetFromJsonAsync<JsonElement>("/api/patients");
        Assert.Single(patients.EnumerateArray());

        var orderResponse = await api.Client.PostAsJsonAsync("/api/orders", new
        {
            patientId = patientId.ToString(), limb = "leg", side = "left", orthoseModelId = "test-model",
            measurements = new Dictionary<string, string> { ["length"] = "42" }
        });
        Assert.Equal(HttpStatusCode.Created, orderResponse.StatusCode);
        var order = await orderResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal($"/api/orders/{order.GetProperty("id").GetGuid()}", orderResponse.Headers.Location?.OriginalString);
        Assert.Equal("in_progress", order.GetProperty("status").GetString());
        Assert.Equal("left", order.GetProperty("side").GetString());

        var orders = await api.Client.GetFromJsonAsync<JsonElement>("/api/orders");
        var listed = Assert.Single(orders.EnumerateArray());
        Assert.Equal(patientId, listed.GetProperty("patient").GetProperty("patientId").GetGuid());
        Assert.Equal("Patient", listed.GetProperty("patient").GetProperty("lastName").GetString());
        Assert.Equal("42", listed.GetProperty("orthosis").GetProperty("measurements").GetProperty("length").GetString());
        Assert.Equal("in_progress", listed.GetProperty("status").GetString());
    }

    [Fact]
    public async Task PatientLookup_RejectsInvalidIdAndReturnsNotFoundForUnknownId()
    {
        await using var api = await ApiHost.StartAsync();
        Assert.Equal(HttpStatusCode.BadRequest, (await api.Client.GetAsync("/api/patients/not-a-guid")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await api.Client.GetAsync($"/api/patients/{Guid.NewGuid()}")).StatusCode);
    }

    [Theory]
    [InlineData("/api/patients")]
    [InlineData("/api/orders")]
    public async Task Create_RejectsEmptyAndInvalidBodies(string path)
    {
        await using var api = await ApiHost.StartAsync();
        var empty = await api.Client.PostAsync(path, new StringContent("", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        var nullBody = await api.Client.PostAsync(path, new StringContent("null", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, nullBody.StatusCode);
        var invalid = await api.Client.PostAsJsonAsync(path, new { });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        var body = await invalid.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Validation failed", body.GetProperty("message").GetString());
        Assert.NotEmpty(body.GetProperty("errors").EnumerateArray());
    }

    [Fact]
    public async Task UploadUrl_RequiresValidBearerTokenAndAllowedExtension()
    {
        await using var api = await ApiHost.StartAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.Client.GetAsync("/api/storage/upload-url?extension=.stl")).StatusCode);
        api.Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "invalid-test-token");
        Assert.Equal(HttpStatusCode.Unauthorized, (await api.Client.GetAsync("/api/storage/upload-url?extension=.stl")).StatusCode);
        Assert.Empty(api.BlobStorage.Extensions);

        api.Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "valid-test-token");
        Assert.Equal(HttpStatusCode.BadRequest, (await api.Client.GetAsync("/api/storage/upload-url?extension=.exe")).StatusCode);
        Assert.Empty(api.BlobStorage.Extensions);
        var response = await api.Client.GetAsync("/api/storage/upload-url?extension=.STL");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("https://example.test/upload", body.GetProperty("uploadUrl").GetString());
        Assert.Equal("test-blob", body.GetProperty("blobName").GetString());
        Assert.Equal(".STL", Assert.Single(api.BlobStorage.Extensions));
    }
}
