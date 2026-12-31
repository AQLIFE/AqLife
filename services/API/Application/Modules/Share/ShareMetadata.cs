using AqLife.Application.Abstractions.Contracts.Share;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace AqLife.Application.Share;

public sealed record ResolveShareUrlRequest([param: Required, StringLength(2048)] string Url);

public sealed record ResolveShareUrlQuery(string Url) : IRequest<ShareMetadataPreview>;

public sealed class ResolveShareUrlHandler(IShareMetadataResolver resolver)
    : IRequestHandler<ResolveShareUrlQuery, ShareMetadataPreview>
{
    public Task<ShareMetadataPreview> Handle(ResolveShareUrlQuery query, CancellationToken cancellationToken)
        => resolver.ResolveAsync(query.Url, cancellationToken);
}
