using Core.Search;
using AqLife.Application.Abstractions.Mapping;
using AqLife.Application.Abstractions.Persistence.Modules;
using AqLife.Application.Abstractions.Persistence.Queries;
using AqLife.Application.Abstractions.Search;
using AqLife.Application.Tag;
using AqLife.Domain.Entities;
using AqLife.Shared.Exceptions;
using AqLife.Shared.Options;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AqLife.Application.Tag.Search
{
    public sealed class TagSearch(
        ISearchMapper<TagQuery, PageResult<TagDto>, EntitySearchCriteria> queryMapper,
        ITagQuerySource querySource,
        IFilePersistence filePersistence,
        IOptions<FilePolicyOption> filePolicy,
        IHttpContextAccessor httpContext,
        IEnumerable<ISearchStrategy<TagEntity, EntitySearchCriteria>> searchStrategies)
        : BaseSearch<TagQuery, PageResult<TagDto>, TagEntity, EntitySearchCriteria>(httpContext, searchStrategies)
    {
        protected override IQueryable<TagEntity> GetQuery() => querySource.Query();

        protected override EntitySearchCriteria MapToCriteria(TagQuery query)
            => queryMapper.ToCriteria(query);

        protected override IQueryable<TagEntity> BuildBaseQuery(IQueryable<TagEntity> queryable, TagQuery query)
            => queryable;

        protected override IQueryable<TagEntity> ApplyResultPolicy(IQueryable<TagEntity> queryable, TagQuery query)
        {
            var publicFileTags = queryable.Where(tag => tag.FileTags.Any(link =>
                !link.File.IsTemplate
                && link.File.PublishMeta.PublishStatus == FileStatus.Published
                && filePolicy.Value.AllowedBlogExtensions.Contains(link.File.Extension)));

            var publicFavoriteTags = queryable.Where(tag =>
                tag.FavoriteTags.Any(link => link.Favorite.IsPublished));

            return query.SearchType switch
            {
                TagQueryType.Default => IsValid
                    ? queryable.Include(tag => tag.FileTags).Include(tag => tag.FavoriteTags)
                    : queryable
                        .Where(tag =>
                            tag.FileTags.Any(link =>
                                !link.File.IsTemplate
                                && link.File.PublishMeta.PublishStatus == FileStatus.Published
                                && filePolicy.Value.AllowedBlogExtensions.Contains(link.File.Extension))
                            || tag.FavoriteTags.Any(link => link.Favorite.IsPublished))
                        .Include(tag => tag.FileTags.Where(link =>
                            !link.File.IsTemplate
                            && link.File.PublishMeta.PublishStatus == FileStatus.Published
                            && filePolicy.Value.AllowedBlogExtensions.Contains(link.File.Extension)))
                        .Include(tag => tag.FavoriteTags.Where(link => link.Favorite.IsPublished)),

                TagQueryType.File => IsValid
                    ? queryable.Include(tag => tag.FileTags)
                    : publicFileTags
                        .Include(tag => tag.FileTags.Where(link =>
                            !link.File.IsTemplate
                            && link.File.PublishMeta.PublishStatus == FileStatus.Published
                            && filePolicy.Value.AllowedBlogExtensions.Contains(link.File.Extension))),

                TagQueryType.Favorite => IsValid
                    ? queryable.Include(tag => tag.FavoriteTags)
                    : publicFavoriteTags
                        .Include(tag => tag.FavoriteTags.Where(link => link.Favorite.IsPublished)),

                _ => throw new RequestFailException("Invalid tag search type")
            };
        }

        protected override IQueryable<TagEntity> ApplyDefaultOrder(IQueryable<TagEntity> queryable, TagQuery query)
            => query.SearchType switch
            {
                TagQueryType.File => queryable.OrderByDescending(tag => tag.FileTags.Count).ThenBy(tag => tag.Name),
                TagQueryType.Favorite => queryable.OrderByDescending(tag => tag.FavoriteTags.Count).ThenBy(tag => tag.Name),
                _ => queryable.OrderByDescending(tag => tag.FileTags.Count + tag.FavoriteTags.Count).ThenBy(tag => tag.Name)
            };
    }
}
