using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Xunit;

namespace IntegrationTests;

[Trait("Category", "FunctionsHost")]
public class OrdersTests(FunctionsHostFixture host) : IClassFixture<FunctionsHostFixture>
{
    [Fact]
    public async Task WithManyOrders_WhenCreated_OrdersHasConsecutiveNumbers()
    {
        const string patientPayload = /*lang=json,strict*/ """{ "firstName": "Test", "lastName": "Patient" }""";
        using var patientResponse = await host.Client.PostAsync("/api/patients", new StringContent(patientPayload, Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.Created, patientResponse.StatusCode);
        var patient = await patientResponse.Content.ReadFromJsonAsync<JsonElement>();
        var patientId = patient.GetProperty("id").GetGuid();
        var firstId = await CreateOrderAsync(patientId);
        var secondId = await CreateOrderAsync(patientId);

        using var response = await host.Client.GetAsync("/api/orders");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var orders = await response.Content.ReadFromJsonAsync<JsonElement>();
        var savedOrders = orders.EnumerateArray().ToDictionary(order => order.GetProperty("id").GetGuid());
        Assert.Equal(2, savedOrders.Count);
        Assert.Equal(1, savedOrders[firstId].GetProperty("orderNumber").GetInt32());
        Assert.Equal(2, savedOrders[secondId].GetProperty("orderNumber").GetInt32());
        Assert.All(savedOrders.Values, order =>
        {
            Assert.Equal(patientId, order.GetProperty("patient").GetProperty("patientId").GetGuid());
            Assert.Equal("Patient", order.GetProperty("patient").GetProperty("lastName").GetString());
            Assert.Equal("42", order.GetProperty("orthosis").GetProperty("measurements").GetProperty("length").GetString());
            Assert.Equal("in_progress", order.GetProperty("status").GetString());
        });
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{}")]
    public async Task CreateRejectsInvalidBody(string body)
    {
        using var response = await host.Client.PostAsync("/api/orders", new StringContent(body, Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        if (body == "{}")
        {
            var result = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Validation failed", result.GetProperty("message").GetString());
            Assert.NotEmpty(result.GetProperty("errors").EnumerateArray());
        }
    }

    private async Task<Guid> CreateOrderAsync(Guid patientId)
    {
        string payload = /*lang=json,strict*/ $$"""
            {
              "patientId": "{{patientId}}",
              "limb": "leg",
              "side": "left",
              "orthoseModelId": "test-model",
              "measurements": { "length": "42" }
            }
            """;
        using var response = await host.Client.PostAsync("/api/orders", new StringContent(payload, Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = order.GetProperty("id").GetGuid();
        Assert.Equal($"/api/orders/{id}", response.Headers.Location?.OriginalString);
        Assert.Equal("left", order.GetProperty("side").GetString());
        return id;
    }
}
