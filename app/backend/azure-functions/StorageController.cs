using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Portal.Services;

namespace azure_functions;

public class StorageController(
    IBlobStorageService blobStorageService,
    IUploadTokenValidator uploadTokenValidator,
    ILogger<StorageController> logger)
{
    // TODO: Allowed extensions are deduplicated in many classes / files. Consider refactoring to a central configuration or constant.
    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".stl", ".obj" };

    private readonly IBlobStorageService _blobStorageService = blobStorageService;
    private readonly IUploadTokenValidator _uploadTokenValidator = uploadTokenValidator;
    private readonly ILogger<StorageController> _logger = logger;

    [Function("get-upload-url")]
    public async Task<IActionResult> GetUploadUrl(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "storage/upload-url")] HttpRequest req)
    {
        string? token = null;
        if (req.Headers.TryGetValue("Authorization", out var authHeader) &&
            authHeader.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            token = authHeader.ToString()["Bearer ".Length..].Trim();
        }

        if (!await _uploadTokenValidator.ValidateAsync(token))
        {
            return new UnauthorizedResult();
        }

        var extension = req.Query["extension"].ToString();

        if (!string.IsNullOrEmpty(extension) && !AllowedExtensions.Contains(extension))
        {
            return new BadRequestObjectResult(new { error = "Invalid file extension. Allowed: .stl, .obj" });
        }

        var result = await _blobStorageService.GetUploadSasUrlAsync(extension);

        _logger.LogInformation("Generated upload SAS URL for blob {BlobName}", result.BlobName);

        return new OkObjectResult(new
        {
            uploadUrl = result.UploadUrl,
            blobUrl = result.BlobUrl,
            blobName = result.BlobName,
        });
    }
}
