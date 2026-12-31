using AqLife.Domain.Entities.Share;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AqLife.Infrastructure.Persistence.Configurations.Share;

public sealed class ShareBackupSourceEntityConfiguration : IEntityTypeConfiguration<ShareBackupSourceEntity>
{
    public void Configure(EntityTypeBuilder<ShareBackupSourceEntity> builder)
    {
        builder.HasIndex(source => new { source.ShareId, source.Priority });

        builder.HasOne(source => source.Share)
            .WithMany(share => share.BackupSources)
            .HasForeignKey(source => source.ShareId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
