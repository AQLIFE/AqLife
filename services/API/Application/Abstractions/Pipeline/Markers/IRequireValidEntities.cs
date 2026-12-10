using AqLife.Shared.Contracts;

namespace AqLife.Application.Abstractions.Pipeline.Markers;

/// <summary>
/// 标识接口，自动检查请求中关联的多个 Entity UID 是否全部存在。
/// </summary>
/// <typeparam name="TEntity">需要检查的实体类型。</typeparam>
public interface IRequireValidEntities<TEntity> where TEntity : IEntity
{
    IEnumerable<Guid> EntityUIDs { get; }
}
