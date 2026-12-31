using AqLife.Domain.Entities.Favorite;
using AqLife.Domain.Entities.File;
using AqLife.Shared.Contracts;
using Microsoft.EntityFrameworkCore;
using Riok.Mapperly.Abstractions;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AqLife.Domain.Entities
{
    [Table("Tags"), Index(nameof(Name), IsUnique = true)]
    public class TagEntity : IEntity
    {
        [Key]
        public Guid UID { get; init; } = Guid.NewGuid();

        [Required, StringLength(32)]
        public string Name { get; private set; } = string.Empty;
        public string? AliasName { get; private set; }

        public ICollection<FileTagEntity> FileTags { get; set; } = [];
        public ICollection<FavoriteTagEntity> FavoriteTags { get; set; } = [];

        /// <summary>根据当前查询加载的引用集合计算数量，避免额外查询。</summary>
        [NotMapped]
        public int TagCount => FileTags.Count + FavoriteTags.Count;

        [MapperConstructor]
        public TagEntity(string name, string? aliasName = null)
        {
            Name = name.Trim();
            AliasName = aliasName?.Trim() ?? Name;
        }

        public void Update(string name, string? aliasName = null)
        {
            Name = name;
            AliasName = aliasName ?? name;
        }
    }
}
