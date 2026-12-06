namespace AqLife.Application.Abstractions.Contracts.File.Storage;

/// <summary>Metadata returned by the object store after a direct browser upload.</summary>
public sealed record DirectObjectMetadata(long ContentLength, string? ETag, string? ContentType);

/// <summary>A completed part in an S3-compatible multipart upload.</summary>
public sealed record DirectMultipartPart(int PartNumber, string ETag);

/// <summary>Server-observed state for a completed Multipart part.</summary>
public sealed record DirectMultipartPartInfo(int PartNumber, string ETag, long Size);
