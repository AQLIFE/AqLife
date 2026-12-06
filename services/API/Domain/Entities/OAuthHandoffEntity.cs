using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AqLife.Domain.Entities;

[Table("OAuthHandoffs")]
[Index(nameof(CodeHash), IsUnique = true)]
public sealed class OAuthHandoffEntity
{
    [Key]
    public Guid UID { get; init; } = Guid.NewGuid();

    [StringLength(64)]
    public string CodeHash { get; init; } = string.Empty;

    public Guid AccountUID { get; init; }

    public DateTimeOffset ExpiresAt { get; init; }

    public DateTimeOffset? ConsumedAt { get; set; }
}
