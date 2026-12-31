using AqLife.Domain.Entities.Share;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace AqLife.Application.Share;

public sealed record ResolveShareUrlRequest([property: Required, StringLength(2048)] string Url);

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

public sealed record ResolveShareUrlQuery(string Url) : IRequest<ShareMetadataPreview>;

public sealed class ResolveShareUrlHandler(IShareMetadataResolver resolver)
    : IRequestHandler<ResolveShareUrlQuery, ShareMetadataPreview>
{
    public Task<ShareMetadataPreview> Handle(ResolveShareUrlQuery query, CancellationToken cancellationToken)
        => resolver.ResolveAsync(query.Url, cancellationToken);
}
