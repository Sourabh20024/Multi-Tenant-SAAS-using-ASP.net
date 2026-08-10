using Microsoft.Extensions.Logging;
using PGMS.Application.Common.Interfaces;

namespace PGMS.Infrastructure.Services;

/// <summary>
/// S3-compatible file storage service stub.
/// Full MinIO / AWS S3 implementation in Phase 3 (Property Images).
/// </summary>
public sealed class FileStorageService(ILogger<FileStorageService> logger) : IFileStorageService
{
    public async Task<FileUploadResult> UploadAsync(Stream content, string fileName, string contentType,
        string? folder = null, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("FILE UPLOAD (stub): FileName={FileName} — configure S3 in Phase 3.", fileName);
        var key = $"{folder}/{Guid.NewGuid():N}_{fileName}".TrimStart('/');
        return await Task.FromResult(new FileUploadResult(key, $"/files/{key}", 0, contentType));
    }

    public async Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("FILE DELETE (stub): Key={Key}", key);
        await Task.CompletedTask;
    }

    public async Task<string> GetPresignedUrlAsync(string key, TimeSpan expiry,
        CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask;
        return $"/files/{key}";
    }
}
