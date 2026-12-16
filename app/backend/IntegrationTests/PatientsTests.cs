using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Xunit;

namespace IntegrationTests;

[Trait("Category", "FunctionsHost")]
public class PatientsTests(FunctionsHostFixture host) : IClassFixture<FunctionsHostFixture>
{
    [Fact]
    public async Task WithExistingPatient_WhenRead_ReturnsPatient()
    {
        const string firstName = "Test";
        const string lastName = "Patient";
        string payload = /*lang=json,strict*/ $$"""
            { "firstName": "{{firstName}}", "lastName": "{{lastName}}" }
            """;
        using var created = await host.Client.PostAsync("/api/patients", new StringContent(payload, Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var patient = await created.Content.ReadFromJsonAsync<JsonElement>();
        var id = patient.GetProperty("id").GetGuid();
        Assert.Equal($"/api/patients/{id}", created.Headers.Location?.OriginalString);

        using var found = await host.Client.GetAsync($"/api/patients/{id}");
        Assert.Equal(HttpStatusCode.OK, found.StatusCode);
        var stored = await found.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(id, stored.GetProperty("id").GetGuid());
        Assert.Equal(firstName, stored.GetProperty("firstName").GetString());
        Assert.Equal(lastName, stored.GetProperty("lastName").GetString());
        using var list = await host.Client.GetAsync("/api/patients");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        var patients = await list.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains(patients.EnumerateArray(), p => p.GetProperty("id").GetGuid() == id);
    }

    [Fact]
    public async Task Patientlookup_Unknownid_ReturnsNotFound()
    {
        using var invalid = await host.Client.GetAsync("/api/patients/not-a-guid");
        using var missing = await host.Client.GetAsync($"/api/patients/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{}")]
    public async Task WithInvalidBody_WhenCreate_ReturnsBadRequest(string body)
    {
        using var response = await host.Client.PostAsync("/api/patients", new StringContent(body, Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        if (body == "{}")
        {
            var result = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Validation failed", result.GetProperty("message").GetString());
            Assert.NotEmpty(result.GetProperty("errors").EnumerateArray());
        }
    }
}
