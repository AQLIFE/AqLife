using AqLife.Domain.Entities;
using AqLife.Domain.Entities.Favorite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AqLife.Infrastructure.Persistence.Configurations.Favorite;

public sealed class FavoriteTagEntityConfiguration : IEntityTypeConfiguration<FavoriteTagEntity>
{
    public void Configure(EntityTypeBuilder<FavoriteTagEntity> builder)
    {
        builder.HasKey(tag => new { tag.FavoriteId, tag.TagId });

        builder.HasOne(tag => tag.Favorite)
            .WithMany(favorite => favorite.Tags)
            .HasForeignKey(tag => tag.FavoriteId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<TagEntity>()
            .WithMany(tag => tag.FavoriteTags)
            .HasForeignKey(tag => tag.TagId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
