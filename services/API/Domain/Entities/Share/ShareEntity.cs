using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AqLife.Domain.Entities.Share;

public enum ShareContentType
{
    Music = 0,
    Article = 1,
    Video = 2
}

public enum SharePlatform
{
    Unknown = 0,
    QQMusic = 1,
    NeteaseMusic = 2,
    Cnblogs = 3,
    Blog = 4,
    Bilibili = 5,
    X = 6
}

/// <summary>
/// 外部平台分享内容。仅保存来源元数据和链接，不托管外部媒体文件。
/// </summary>
[Table("Shares")]
public sealed class ShareEntity
{
    [Key]
    public Guid UID { get; init; } = Guid.NewGuid();

    [Required, StringLength(300)]
    public string Title { get; private set; } = string.Empty;

    [StringLength(160)]
    public string? Creator { get; private set; }

    [Required]
    public ShareContentType ContentType { get; private set; }

    [Required]
    public SharePlatform Platform { get; private set; }

    [Required, StringLength(2048)]
    public string OriginalUrl { get; private set; } = string.Empty;

    public DateTimeOffset SharedAt { get; private set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? PublishedAt { get; private set; }

    [Column(TypeName = "text")]
    public string? Description { get; private set; }

    [StringLength(2048)]
    public string? CoverUrl { get; private set; }

    [StringLength(2048)]
    public string? CoverSourceUrl { get; private set; }

    public DateTimeOffset? CoverUpdatedAt { get; private set; }

    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; private set; } = DateTimeOffset.UtcNow;

    public ICollection<ShareBackupSourceEntity> BackupSources { get; private set; } = new List<ShareBackupSourceEntity>();

    private ShareEntity() { }

    public ShareEntity(
        string title,
        string originalUrl,
        ShareContentType contentType,
        SharePlatform platform,
        string? creator = null,
        string? description = null,
        DateTimeOffset? publishedAt = null,
        string? coverUrl = null,
        string? coverSourceUrl = null)
    {
        UpdateMetadata(title, originalUrl, contentType, platform, creator, description, publishedAt);
        SetCover(coverUrl, coverSourceUrl);
    }

    public void UpdateMetadata(
        string title,
        string originalUrl,
        ShareContentType contentType,
        SharePlatform platform,
        string? creator,
        string? description,
        DateTimeOffset? publishedAt)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("分享标题不能为空。", nameof(title));
        if (!Uri.TryCreate(originalUrl, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || !string.IsNullOrEmpty(uri.UserInfo))
            throw new ArgumentException("分享来源必须是有效且不包含用户凭据的 HTTP 或 HTTPS 链接。", nameof(originalUrl));
        if (!Enum.IsDefined(contentType))
            throw new ArgumentOutOfRangeException(nameof(contentType));
        if (!Enum.IsDefined(platform))
            throw new ArgumentOutOfRangeException(nameof(platform));

        Title = title.Trim();
        OriginalUrl = uri.ToString();
        ContentType = contentType;
        Platform = platform;
        Creator = string.IsNullOrWhiteSpace(creator) ? null : creator.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        PublishedAt = publishedAt;
        Touch();
    }

    /// <summary>
    /// 完整替换自动解析封面和手动备用封面；null/空值表示清除对应地址。
    /// </summary>
    public void SetCover(string? coverUrl, string? coverSourceUrl)
    {
        // Normalize both values before mutating the entity so invalid input cannot
        // leave one of the two cover fields partially updated.
        var normalizedCover = NormalizeHttpUrl(coverUrl, nameof(coverUrl));
        var normalizedSource = NormalizeHttpUrl(coverSourceUrl, nameof(coverSourceUrl));

        if (CoverUrl == normalizedCover && CoverSourceUrl == normalizedSource)
            return;

        CoverUrl = normalizedCover;
        CoverSourceUrl = normalizedSource;
        CoverUpdatedAt = DateTimeOffset.UtcNow;
        Touch();
    }

    private static string? NormalizeHttpUrl(string? value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || !string.IsNullOrEmpty(uri.UserInfo))
            throw new ArgumentException("封面地址必须是有效且不包含用户凭据的 HTTP 或 HTTPS 链接。", parameterName);

        return uri.ToString();
    }

    public void SetSharedAt(DateTimeOffset sharedAt)
    {
        SharedAt = sharedAt;
        Touch();
    }

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}
