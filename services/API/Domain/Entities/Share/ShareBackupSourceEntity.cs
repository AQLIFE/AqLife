using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AqLife.Domain.Entities.Share;

public enum ShareBackupAccessMethod
{
    Rss = 0,
    Api = 1,
    AlternativePublisher = 2
}

/// <summary>
/// Share 的备用内容来源。用于主来源不可用时按优先级寻找替代访问方式。
/// </summary>
[Table("ShareBackupSources")]
public sealed class ShareBackupSourceEntity
{
    [Key]
    public Guid UID { get; init; } = Guid.NewGuid();

    [Required]
    public Guid ShareId { get; private set; }

    [Required]
    public ShareBackupAccessMethod AccessMethod { get; private set; }

    [Required, StringLength(2048)]
    public string BackupUrl { get; private set; } = string.Empty;

    /// <summary>数值越小，尝试优先级越高。</summary>
    public int Priority { get; private set; }

    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; private set; } = DateTimeOffset.UtcNow;

    [ForeignKey(nameof(ShareId))]
    public ShareEntity Share { get; private set; } = null!;

    private ShareBackupSourceEntity() { }

    public ShareBackupSourceEntity(
        Guid shareId,
        ShareBackupAccessMethod accessMethod,
        string backupUrl,
        int priority = 0)
    {
        Update(shareId, accessMethod, backupUrl, priority);
    }

    public void Update(
        Guid shareId,
        ShareBackupAccessMethod accessMethod,
        string backupUrl,
        int priority)
    {
        if (shareId == Guid.Empty)
            throw new ArgumentException("分享 ID 不能为 Empty。", nameof(shareId));
        if (!Enum.IsDefined(accessMethod))
            throw new ArgumentOutOfRangeException(nameof(accessMethod));
        if (!Uri.TryCreate(backupUrl, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || !string.IsNullOrEmpty(uri.UserInfo))
            throw new ArgumentException("备用来源必须是有效且不包含用户凭据的 HTTP 或 HTTPS 链接。", nameof(backupUrl));
        if (priority < 0)
            throw new ArgumentOutOfRangeException(nameof(priority), "优先级不能小于 0。");

        ShareId = shareId;
        AccessMethod = accessMethod;
        BackupUrl = uri.ToString();
        Priority = priority;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
