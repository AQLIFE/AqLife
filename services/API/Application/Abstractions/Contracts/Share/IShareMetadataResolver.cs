using AqLife.Domain.Entities.Share;

namespace AqLife.Application.Abstractions.Contracts.Share;

public sealed record ShareMetadataPreview(
    string OriginalUrl,
    ShareContentType ContentType,
    SharePlatform Platform,
    string? Title,
    string? Creator,
    string? Description,
    DateTimeOffset? PublishedAt,
    string? CoverUrl,
    bool IsSupportedPlatform,
    bool MetadataResolved,
    string? Message);

public interface IShareMetadataResolver
{
    Task<ShareMetadataPreview> ResolveAsync(string url, CancellationToken cancellationToken);
}
