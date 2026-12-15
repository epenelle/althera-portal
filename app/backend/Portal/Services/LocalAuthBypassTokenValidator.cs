namespace Portal.Services;

public sealed class LocalAuthBypassTokenValidator : IUploadTokenValidator
{
    public Task<bool> ValidateAsync(string? token) => Task.FromResult(true);
}
