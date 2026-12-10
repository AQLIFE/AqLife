using AqLife.Application.Abstractions.Commands;
using AqLife.Application.Abstractions.Pipeline.Markers;
using AqLife.Domain.Entities;
using AqLife.Domain.Entities.File;
using System.ComponentModel.DataAnnotations;

namespace AqLife.Application.Favorite;

public record CreateFavoriteCommand(
    [Required, StringLength(160)] string Title,
    string Description,
    Guid CID,
    string? SourceUrl,
    int SortOrder = 0,
    IEnumerable<Guid>? Media = null,
    IEnumerable<Guid>? TagIds = null
) : ICreateCommand<Guid>,
    IRequireValidEntities<TagEntity>,
    IRequireValidEntities<FileMetaEntity>
{
    IEnumerable<Guid> IRequireValidEntities<TagEntity>.EntityUIDs
        => (TagIds ?? []).Where(uid => uid != Guid.Empty).Distinct();

    IEnumerable<Guid> IRequireValidEntities<FileMetaEntity>.EntityUIDs
        => (Media ?? []).Where(uid => uid != Guid.Empty).Distinct();
}
