using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AqLife.Domain.Entities;

[Table("OAuthTransactions")]
[Index(nameof(StateHash), IsUnique = true)]
public sealed class OAuthTransactionEntity
{
    [Key]
    public Guid UID { get; init; } = Guid.NewGuid();

    [StringLength(64)]
    public string StateHash { get; init; } = string.Empty;

    [StringLength(128)]
    public string CodeVerifier { get; init; } = string.Empty;

    [StringLength(16)]
    public string Purpose { get; init; } = string.Empty;

    public Guid? AccountUID { get; init; }

    public DateTimeOffset ExpiresAt { get; init; }

    public DateTimeOffset? ConsumedAt { get; set; }
}
