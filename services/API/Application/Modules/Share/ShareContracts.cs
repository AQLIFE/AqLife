using AqLife.Domain.Entities.Share;
using System.ComponentModel.DataAnnotations;

namespace AqLife.Application.Share;

public sealed record CreateShareRequest(
    [Required, StringLength(300)] string Title,
    [Required, StringLength(2048)] string OriginalUrl,
    ShareContentType ContentType,
    SharePlatform Platform,
    [StringLength(160)] string? Creator = null,
    string? Description = null,
    DateTimeOffset? PublishedAt = null,
    DateTimeOffset? SharedAt = null,
    string? CoverUrl = null,
    string? CoverSourceUrl = null,
    IReadOnlyList<ShareBackupSourceInput>? BackupSources = null);

public sealed record UpdateShareRequest(
    [Required, StringLength(300)] string Title,
    [Required, StringLength(2048)] string OriginalUrl,
    ShareContentType ContentType,
    SharePlatform Platform,
    [StringLength(160)] string? Creator = null,
    string? Description = null,
    DateTimeOffset? PublishedAt = null,
    DateTimeOffset? SharedAt = null,
    string? CoverUrl = null,
    string? CoverSourceUrl = null);

public sealed record ShareBackupSourceInput(
    ShareBackupAccessMethod AccessMethod,
    [Required, StringLength(2048)] string BackupUrl,
    [Range(0, int.MaxValue)] int Priority = 0);

public sealed record ShareDto(
    Guid Uid,
    string Title,
    string? Creator,
    ShareContentType ContentType,
    SharePlatform Platform,
    string OriginalUrl,
    DateTimeOffset SharedAt,
    DateTimeOffset? PublishedAt,
    string? Description,
    string? CoverUrl,
    string? CoverSourceUrl,
    DateTimeOffset? CoverUpdatedAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<ShareBackupSourceDto> BackupSources);

public sealed record ShareBackupSourceDto(
    Guid Uid,
    Guid ShareId,
    ShareBackupAccessMethod AccessMethod,
    string BackupUrl,
    int Priority,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
