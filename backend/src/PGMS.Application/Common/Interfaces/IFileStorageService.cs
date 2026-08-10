namespace PGMS.Application.Common.Interfaces;

/// <summary>Result of a file upload operation.</summary>
public sealed record FileUploadResult(string Key, string Url, long SizeBytes, string ContentType);

/// <summary>Abstraction over S3-compatible file storage (MinIO / AWS S3 / Cloudflare R2).</summary>
public interface IFileStorageService
{
    Task<FileUploadResult> UploadAsync(Stream content, string fileName, string contentType,
        string? folder = null, CancellationToken cancellationToken = default);

    Task DeleteAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>Generates a pre-signed URL for temporary access to a private object.</summary>
    Task<string> GetPresignedUrlAsync(string key, TimeSpan expiry, CancellationToken cancellationToken = default);
}
