using Azure.Storage.Blobs;
using Azure.Storage.Sas;
using Microsoft.Extensions.Options;
using Portal.Options;
using Portal.Tenancy;

namespace Portal.Services;

public class BlobStorageService : IBlobStorageService
{
    private readonly AzureBlobStorageOptions _options;

    private readonly OrganizationContext _organizationCtx;

    public BlobStorageService(IOptions<AzureBlobStorageOptions> options, OrganizationContext organizationCtx)
    {
        _options = options.Value;
        _organizationCtx = organizationCtx;
    }

    // TODO: we don't need an async method.
    public Task<BlobUploadSasResult> GetUploadSasUrlAsync(string? fileExtension)
    {
        string extension = fileExtension ?? string.Empty;
        if (!ScanBlobName.IsAllowedExtension(extension))
        {
            throw new ArgumentException("Unsupported scan file extension.", nameof(fileExtension));
        }

        string blobName = ScanBlobName.Create(_organizationCtx.Key, extension);

        // TODO: Cache the client in the .ctor to avoid recreating the connection on every call, may impact performance.
        var blobServiceClient = new BlobServiceClient(_options.ConnectionString);
        var containerClient = blobServiceClient.GetBlobContainerClient(_options.ContainerName);
        var blobClient = containerClient.GetBlobClient(blobName);

        var sasUri = blobClient.GenerateSasUri(
            BlobSasPermissions.Write | BlobSasPermissions.Create,
            DateTimeOffset.UtcNow.AddMinutes(15));
        
        return Task.FromResult(new BlobUploadSasResult(
            UploadUrl: sasUri.ToString(),
            BlobUrl: blobClient.Uri.AbsoluteUri,
            BlobName: blobName));
    }
}
