using AqLife.Application.Abstractions.Persistence;
using AqLife.Application.Abstractions.Pipeline.Markers;
using AqLife.Shared.Contracts;
using AqLife.Shared.Exceptions;

namespace Core.Validators;

/// <summary>
/// 验证请求关联的实体集合是否全部存在。
/// </summary>
public class EntitiesExistenceValidator<TRequest, TEntity>(
    IEntityExistenceChecker<TEntity> existenceChecker) : AbstractValidator<TRequest>
    where TRequest : IRequireValidEntities<TEntity>
    where TEntity : class, IEntity
{
    protected override string ErrorMessage { init; get; } = "一个或多个关联资源不存在";

    protected override async Task<bool> IsValidAsync(TRequest query, CancellationToken ct)
    {
        var entityUIDs = query.EntityUIDs.Distinct().ToArray();
        if (entityUIDs.Any(uid => uid == Guid.Empty)) return false;
        return await existenceChecker.AllExistAsync(entityUIDs, ct);
    }

    protected override Exception CreateException(string message)
        => new ResourceNotFoundException(message);
}
