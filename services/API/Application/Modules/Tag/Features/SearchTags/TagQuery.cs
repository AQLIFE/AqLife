using AqLife.Application.Abstractions.Commands;
using AqLife.Application.Abstractions.Search;

namespace AqLife.Application.Tag;

public enum TagQueryType
{
    Default,
    File,
    Favorite
}

/// <summary>按博文、收藏或全部引用来源查询标签。</summary>
public record TagQuery(
    Guid? UID = null,
    string? Tag = null,
    TagQueryType SearchType = TagQueryType.File,
    int Page = 1,
    int PageSize = 50) : IPageQuery, IQuery<PageResult<TagDto>>;
