using AqLife.Domain.Entities.Share;

namespace AqLife.Application.Share;

public sealed record CreateShareRequest(
    string Title,
    string OriginalUrl,
    ShareContentType ContentType,
    SharePlatform Platform,
    string? Creator = null,
    string? Description = null,
    DateTimeOffset? PublishedAt = null,
    DateTimeOffset? SharedAt = null,
    string? CoverUrl = null,
    string? CoverSourceUrl = null,
    IReadOnlyList<ShareBackupSourceInput>? BackupSources = null);

public sealed record UpdateShareRequest(
    string Title,
    string OriginalUrl,
    ShareContentType ContentType,
    SharePlatform Platform,
    string? Creator = null,
    string? Description = null,
    DateTimeOffset? PublishedAt = null,
    DateTimeOffset? SharedAt = null,
    string? CoverUrl = null,
    string? CoverSourceUrl = null);

public sealed record ShareBackupSourceInput(
    ShareBackupAccessMethod AccessMethod,
    string BackupUrl,
    int Priority = 0);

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
