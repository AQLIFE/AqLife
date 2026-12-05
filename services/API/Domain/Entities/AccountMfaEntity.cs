using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AqLife.Domain.Entities;

[Table("AccountMfa")]
public sealed class AccountMfaEntity
{
    [Key]
    public Guid AccountUID { get; init; }

    [StringLength(2048)]
    public string? SecretProtected { get; set; }

    [StringLength(2048)]
    public string? PendingSecretProtected { get; set; }

    public bool Enabled { get; set; }

    public long? LastTotpStep { get; set; }

    public string RecoveryCodesJson { get; set; } = "[]";

    public DateTimeOffset? UpdatedAt { get; set; }
}
