using AqLife.Domain.Entities.File;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AqLife.Infrastructure.Persistence.Configurations.File;

public sealed class BlogAccessRecordEntityConfiguration : IEntityTypeConfiguration<BlogAccessRecordEntity>
{
    public void Configure(EntityTypeBuilder<BlogAccessRecordEntity> builder)
    {
        builder.HasIndex(record => new { record.FileUID, record.OccurredAt });
        builder.HasIndex(record => new { record.IPAddress, record.OccurredAt });
    }
}
