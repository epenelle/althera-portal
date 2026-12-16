using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Portal.Services;

namespace azure_functions;

public class StorageController(
    IBlobStorageService blobStorageService,
    ILogger<StorageController> logger)
{
    [Function("get-upload-url")]
    public async Task<IActionResult> GetUploadUrl(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "storage/upload-url")] HttpRequest req)
    {
        var extension = req.Query["extension"].ToString();

        if (!ScanBlobName.IsAllowedExtension(extension))
        {
            return new BadRequestObjectResult(new { error = "Invalid file extension. Allowed: .stl, .obj" });
        }

        var result = await blobStorageService.GetUploadSasUrlAsync(extension);

        logger.LogInformation("Generated upload SAS URL for blob {BlobName}", result.BlobName);

        return new OkObjectResult(new
        {
            uploadUrl = result.UploadUrl,
            blobUrl = result.BlobUrl,
            blobName = result.BlobName,
        });
    }
}
