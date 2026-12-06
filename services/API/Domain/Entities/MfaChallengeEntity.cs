using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AqLife.Domain.Entities;

[Table("MfaChallenges")]
[Index(nameof(ChallengeHash), IsUnique = true)]
[Index(nameof(AccountUID))]
public sealed class MfaChallengeEntity
{
    [Key]
    public Guid UID { get; init; } = Guid.NewGuid();

    [StringLength(64)]
    public string ChallengeHash { get; init; } = string.Empty;

    public Guid AccountUID { get; init; }

    public DateTimeOffset ExpiresAt { get; init; }

    public int Attempts { get; set; }

    public DateTimeOffset? ConsumedAt { get; set; }
}
