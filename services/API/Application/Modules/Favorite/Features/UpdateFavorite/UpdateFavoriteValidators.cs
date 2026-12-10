using AqLife.Application.Abstractions.Persistence;
using AqLife.Application.Favorite;
using AqLife.Domain.Entities;
using Core.Validators;

namespace AqLife.Application.Favorite.Validator
{
    public class UpdateValidCategoryFavoriteValidator(IEntityExistenceChecker<CategoryEntity> categories)
        : AbstractValidator<UpdateFavoriteCommand>
    {
        protected override string ErrorMessage { init; get; } = "Favorite 必须指定一个有效分类";
        protected override async Task<bool> IsValidAsync(UpdateFavoriteCommand command, CancellationToken ct)
            => command.CID is Guid categoryId && await categories.ExistsAsync(categoryId, ct);
    }
}
