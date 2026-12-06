namespace AqLife.Application.Abstractions.Contracts.File.Storage;

/// <summary>
/// Object-storage capabilities used by browser-direct transfer workflows.
/// Implementations must keep credentials on the server and return short-lived presigned URLs.
/// </summary>
public interface IDirectFileStorage
{
    Task<string> CreateUploadUrlAsync(
        string key,
        string contentType,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken = default);

    Task<string> CreateReadUrlAsync(
        string key,
        DateTimeOffset expiresAt,
        string contentType,
        string fileName,
        bool download,
        CancellationToken cancellationToken = default);

    Task<DirectObjectMetadata> GetMetadataAsync(
        string key,
        CancellationToken cancellationToken = default);

    Task<string> CreateMultipartUploadAsync(
        string key,
        string contentType,
        CancellationToken cancellationToken = default);

    Task<string> CreateMultipartPartUploadUrlAsync(
        string key,
        string uploadId,
        int partNumber,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<DirectMultipartPartInfo>> ListMultipartPartsAsync(
        string key,
        string uploadId,
        CancellationToken cancellationToken = default);

    Task CompleteMultipartUploadAsync(
        string key,
        string uploadId,
        IReadOnlyCollection<DirectMultipartPart> parts,
        CancellationToken cancellationToken = default);

    Task AbortMultipartUploadAsync(
        string key,
        string uploadId,
        CancellationToken cancellationToken = default);
}
