using AqLife.Application.Abstractions.Contracts.File.Storage;

namespace AqLife.Infrastructure.FileStorage;

/// <summary>
/// Direct browser transfer requires an S3-compatible object store. The local test/development
/// storage intentionally does not expose local filesystem paths as browser URLs.
/// </summary>
public sealed class LocalDirectFileStorage : IDirectFileStorage
{
    private static NotSupportedException Unsupported()
        => new("Browser-direct file transfer is available only when an S3-compatible object storage provider is configured.");

    public Task<string> CreateUploadUrlAsync(string key, string contentType, DateTimeOffset expiresAt, CancellationToken cancellationToken = default)
        => Task.FromException<string>(Unsupported());

    public Task<string> CreateReadUrlAsync(string key, DateTimeOffset expiresAt, string contentType, string fileName, bool download, CancellationToken cancellationToken = default)
        => Task.FromException<string>(Unsupported());

    public Task<DirectObjectMetadata> GetMetadataAsync(string key, CancellationToken cancellationToken = default)
        => Task.FromException<DirectObjectMetadata>(Unsupported());

    public Task<string> CreateMultipartUploadAsync(string key, string contentType, CancellationToken cancellationToken = default)
        => Task.FromException<string>(Unsupported());

    public Task<string> CreateMultipartPartUploadUrlAsync(string key, string uploadId, int partNumber, DateTimeOffset expiresAt, CancellationToken cancellationToken = default)
        => Task.FromException<string>(Unsupported());

    public Task<IReadOnlyCollection<DirectMultipartPartInfo>> ListMultipartPartsAsync(string key, string uploadId, CancellationToken cancellationToken = default)
        => Task.FromException<IReadOnlyCollection<DirectMultipartPartInfo>>(Unsupported());

    public Task CompleteMultipartUploadAsync(string key, string uploadId, IReadOnlyCollection<DirectMultipartPart> parts, CancellationToken cancellationToken = default)
        => Task.FromException(Unsupported());

    public Task AbortMultipartUploadAsync(string key, string uploadId, CancellationToken cancellationToken = default)
        => Task.FromException(Unsupported());
}
