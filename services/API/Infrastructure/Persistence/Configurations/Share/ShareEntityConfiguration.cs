using AqLife.Domain.Entities.Share;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AqLife.Infrastructure.Persistence.Configurations.Share;

public sealed class ShareEntityConfiguration : IEntityTypeConfiguration<ShareEntity>
{
    public void Configure(EntityTypeBuilder<ShareEntity> builder)
    {
        builder.HasIndex(share => share.SharedAt);
        builder.HasIndex(share => new { share.ContentType, share.Platform });
    }
}
