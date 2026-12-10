using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AqLife.Domain.Entities.File;

/// <summary>博文访问与阅读完成事件。</summary>
[Table("BlogAccessRecords")]
public sealed class BlogAccessRecordEntity
{
    [Key]
    public Guid UID { get; init; } = Guid.NewGuid();

    public Guid FileUID { get; init; }

    public Guid? AccountUID { get; init; }

    [Required, MaxLength(32)]
    public string EventType { get; init; } = string.Empty;

    [Required, MaxLength(45)]
    public string IPAddress { get; init; } = string.Empty;

    [MaxLength(512)]
    public string? UserAgent { get; init; }

    public DateTimeOffset OccurredAt { get; init; } = DateTimeOffset.UtcNow;

    public BlogAccessRecordEntity(Guid fileUid, string eventType, string ipAddress, string? userAgent, Guid? accountUid)
    {
        if (fileUid == Guid.Empty) throw new ArgumentException("博文 UID 不能为空。", nameof(fileUid));
        FileUID = fileUid;
        EventType = eventType;
        IPAddress = ipAddress;
        UserAgent = userAgent;
        AccountUID = accountUid;
    }
}

public static class BlogAccessEventType
{
    public const string Requested = "Requested";
    public const string ReadCompleted = "ReadCompleted";
}
