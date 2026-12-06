using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AqLife.Domain.Entities;

[Table("ExternalLogins")]
[Index(nameof(Provider), nameof(ProviderUserId), IsUnique = true)]
[Index(nameof(AccountUID), nameof(Provider), IsUnique = true)]
public sealed class ExternalLoginEntity
{
    [Key]
    public Guid UID { get; init; } = Guid.NewGuid();

    public Guid AccountUID { get; init; }

    [StringLength(32)]
    public string Provider { get; init; } = "GitHub";

    [StringLength(128)]
    public string ProviderUserId { get; init; } = string.Empty;

    [StringLength(128)]
    public string ProviderLogin { get; set; } = string.Empty;

    public DateTimeOffset LinkedAt { get; init; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? LastUsedAt { get; set; }
}
