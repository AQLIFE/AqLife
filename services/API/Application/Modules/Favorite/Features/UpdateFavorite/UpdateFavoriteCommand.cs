using AqLife.Application.Abstractions.Commands;
using AqLife.Application.Abstractions.Pipeline.Markers;
using AqLife.Domain.Entities;
using AqLife.Domain.Entities.File;
using System.ComponentModel.DataAnnotations;

namespace AqLife.Application.Favorite;

public record FavoriteMediaInput(Guid FileId, [property: StringLength(24)] string Role = "Image", int SortOrder = 0);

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
        => (TagIds ?? []).Distinct();

    IEnumerable<Guid> IRequireValidEntities<FileMetaEntity>.EntityUIDs
        => (Media ?? []).Select(media => media.FileId)
            .Distinct();
}

public record SetFavoritePublishedCommand(Guid UID, bool IsPublished) : IUpdateCommand;
