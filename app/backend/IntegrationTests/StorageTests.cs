using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace IntegrationTests;

[Trait("Category", "FunctionsHost")]
public class StorageTests(FunctionsHostFixture host) : IClassFixture<FunctionsHostFixture>
{
    [Fact]
    public async Task UploadRequiresAValidTokenAndItsSignedUrlWritesToBlobStorage()
    {
        const string path = "/api/storage/upload-url?extension=.stl";
        using var anonymous = await host.Client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        using var expired = await GetWithToken(path, host.CreateToken(DateTime.UtcNow.AddMinutes(-5)));
        Assert.Equal(HttpStatusCode.Unauthorized, expired.StatusCode);

        using var invalidExtension = await GetWithToken("/api/storage/upload-url?extension=.exe", host.CreateToken());
        Assert.Equal(HttpStatusCode.BadRequest, invalidExtension.StatusCode);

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

}
