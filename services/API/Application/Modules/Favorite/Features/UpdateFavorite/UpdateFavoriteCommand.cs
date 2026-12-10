using AqLife.Application.Abstractions.Commands;
using AqLife.Application.Abstractions.Pipeline.Markers;
using AqLife.Domain.Entities;
using AqLife.Domain.Entities.File;
using System.ComponentModel.DataAnnotations;

namespace AqLife.Application.Favorite;

public record FavoriteMediaInput(Guid FavoriteId, Guid FileId, int SortOrder = 0) : IUpdateCommand;

public record UpdateFavoriteCommand(
    Guid UID,
    [Required, StringLength(160)] string Title,
    Guid? CID,
    string? Description,
    string? SourceUrl,
    int SortOrder = 0,
    IEnumerable<FavoriteMediaInput>? Media = null,
    IEnumerable<Guid>? TagIds = null
) : IUpdateCommand,
    IRequireValidEntities<TagEntity>,
    IRequireValidEntities<FileMetaEntity>
{
    IEnumerable<Guid> IRequireValidEntities<TagEntity>.EntityUIDs
        => (TagIds ?? []).Where(uid => uid != Guid.Empty).Distinct();

    IEnumerable<Guid> IRequireValidEntities<FileMetaEntity>.EntityUIDs
        => (Media ?? []).Select(media => media.FileId)
            .Where(uid => uid != Guid.Empty).Distinct();
}

public record SetFavoritePublishedCommand(Guid UID, bool IsPublished) : IUpdateCommand;
