using AqLife.Application.Plan.Todo;
using AqLife.Domain.Entities.DevPlan;
using AqLife.Shared.Exceptions;
using Core.Validators;
using Microsoft.EntityFrameworkCore;
namespace AqLife.Application.Plan.Todo.Validator;


/// <summary>
/// Todo 存在性 : 前置Todo是否存在
/// </summary>
/// <param name="db"></param>
public sealed class AddTodoDependencyPredecessorIdExistsValidator(AqLife.Application.Abstractions.Persistence.Modules.IPlanPersistence persistence) : AbstractValidator<AddTodoDependencyCommand>
{
    protected override string ErrorMessage { init; get; } = "前置任务依赖不存在";
    protected override async Task<bool> IsValidAsync(AddTodoDependencyCommand command, CancellationToken ct)
    => await persistence.Todos.AnyAsync(x => x.UID == command.PredecessorId, ct);
    protected override Exception CreateException(string message) => new ResourceNotFoundException(message);
}

/// <summary>
/// Todo 存在性 : 继任者是否存在
/// </summary>
/// <param name="db"></param>
public sealed class AddTodoDependencySuccessorIdExistsValidator(AqLife.Application.Abstractions.Persistence.Modules.IPlanPersistence persistence) : AbstractValidator<AddTodoDependencyCommand>
{
    protected override string ErrorMessage { init; get; } = "继任者任务不存在";
    protected override async Task<bool> IsValidAsync(AddTodoDependencyCommand command, CancellationToken ct)
    => await persistence.Todos.AnyAsync(x => x.UID == command.SuccessorId, ct);
    protected override Exception CreateException(string message) => new ResourceNotFoundException(message);
}
/// <summary>
/// 计划归属
/// </summary>
/// <param name="db"></param>
public sealed class AddTodoDependencyPlanLegalityValidator(AqLife.Application.Abstractions.Persistence.Modules.IPlanPersistence persistence) : AbstractValidator<AddTodoDependencyCommand>
{
    protected override string ErrorMessage { init; get; } = "创建的依赖关系中存在不属于当前计划的任务";
    protected override async Task<bool> IsValidAsync(AddTodoDependencyCommand command, CancellationToken ct)
    {
        TodoEntity successor = await persistence.Todos.SingleOrDefaultAsync(e => e.UID == command.SuccessorId, ct) ?? throw new RequestCheckException("非预期异常,无法执行");
        TodoEntity predecessor = await persistence.Todos.SingleOrDefaultAsync(e => e.UID == command.PredecessorId, ct) ?? throw new RequestCheckException("非预期异常,无法执行");
        return successor.PlanId == predecessor.PlanId && successor.PlanId == command.PlanId;
    }
    protected override Exception CreateException(string message) => new ResourceNotFoundException(message);
}
/// <summary>
/// 自身依赖
/// </summary>
/// <param name="db"></param>
public sealed class AddTodoDependencyLegalityValidator : AbstractValidator<AddTodoDependencyCommand>
{
    protected override string ErrorMessage { init; get; } = "目标任务不能是自身的依赖";
    protected override Task<bool> IsValidAsync(AddTodoDependencyCommand command, CancellationToken ct)
    => Task.FromResult(command.PredecessorId != command.SuccessorId);
    protected override Exception CreateException(string message) => new ResourceNotFoundException(message);
}

/// <summary>
/// 重复依赖
/// </summary>
/// <param name="db"></param>
public sealed class AddTodoDependencyRepetitivenessValidator(AqLife.Application.Abstractions.Persistence.Modules.IPlanPersistence persistence) : AbstractValidator<AddTodoDependencyCommand>
{
    protected override string ErrorMessage { init; get; } = "该依赖关系已存在";
    protected override async Task<bool> IsValidAsync(AddTodoDependencyCommand command, CancellationToken ct)
    => !await persistence.TodoDependencies.AnyAsync(e => e.PredecessorId == command.PredecessorId && e.SuccessorId == command.SuccessorId && e.Type == command.Type, ct);
    protected override Exception CreateException(string message) => new DomainLegalityException(message);
}
/// <summary>
/// 归档合法性
/// </summary>
/// <param name="db"></param>
public sealed class AddTodoDependencyArchiveLegalityValidator(AqLife.Application.Abstractions.Persistence.Modules.IPlanPersistence persistence) : AbstractValidator<AddTodoDependencyCommand>
{
    protected override string ErrorMessage { init; get; } = "依赖关系中存在归档任务,禁止创建";
    protected override async Task<bool> IsValidAsync(AddTodoDependencyCommand command, CancellationToken ct)
    {
        TodoEntity successorTodo = await persistence.Todos.SingleOrDefaultAsync(todo => todo.UID == command.SuccessorId, ct) ?? throw new ResourceNotFoundException("不存在的继任Id"); // 当前想要添加依赖的 任务
        TodoEntity predecessorTodo = await persistence.Todos.SingleOrDefaultAsync(todo => todo.UID == command.PredecessorId, ct) ?? throw new ResourceNotFoundException("不存在的前置Id"); // 即将添加的 继任者
        return !successorTodo.IsArchived && !predecessorTodo.IsArchived;
    }
    protected override Exception CreateException(string message) => new DomainLegalityException(message);
}

/// <summary>
/// 图循环检查 :检查即将创建的依赖是否存在循环引用;疑似可以替代 AddTodoDependencyLegalityValidator
/// </summary>
/// <param name="db"></param>
public sealed class AddTodoDependencyGraphValidator(AqLife.Application.Abstractions.Persistence.Modules.IPlanPersistence persistence) : AbstractValidator<AddTodoDependencyCommand>
{
    protected override string ErrorMessage { init; get; } = "禁止创建循环依赖";
    protected override async Task<bool> IsValidAsync(AddTodoDependencyCommand command, CancellationToken ct)
    {
        //IIncludableQueryable<DevelopmentPlanEntity, IEnumerable<TodoEntity>> todos = persistence.DevelopmentPlans.Include(e => e.Todos.Where(todo => !todo.IsArchived));//已存在的计划内todo

        IDictionary<Guid, Guid[]> Adjacency = await persistence.TodoDependencies.Where(e => e.PlanId == command.PlanId && e.Type == command.Type)
                .GroupBy(x => x.PredecessorId)
                .ToDictionaryAsync(g => g.Key, g => g.Select(x => x.SuccessorId).ToArray(), ct);
        Stack<Guid> Pending = new();    // 存储所有发现的前继任者ID
        HashSet<Guid> Visited = new();  // 存储已经检查过的前继任者ID
        Pending.Push(command.SuccessorId);
        return CanAddDependency(command.PredecessorId, ref Pending, ref Visited, Adjacency);
    }
    protected override Exception CreateException(string message) => new DomainLegalityException(message);

    bool CanAddDependency(in Guid PredecessorId, ref Stack<Guid> pending, ref HashSet<Guid> visited, in IDictionary<Guid, Guid[]> adjacency)
    {
        while (pending.Count > 0)
        {
            var current = pending.Pop();

            if (!visited.Add(current))
                continue;

            if (current == PredecessorId)
                return false;

            if (adjacency.TryGetValue(current, out var successors))
            {
                foreach (var sr in successors)
                    pending.Push(sr);
            }
        }
        return true;
    }
}

/// <summary>一个子任务只能属于一个父任务。</summary>
public sealed class AddTodoDependencySingleParentValidator(AqLife.Application.Abstractions.Persistence.Modules.IPlanPersistence persistence) : AbstractValidator<AddTodoDependencyCommand>
{
    protected override string ErrorMessage { init; get; } = "一个子任务只能有一个父任务";
    protected override async Task<bool> IsValidAsync(AddTodoDependencyCommand command, CancellationToken ct)
        => command.Type != AqLife.Shared.Options.DependencyType.ParentChild
            || !await persistence.TodoDependencies.AnyAsync(e => e.Type == AqLife.Shared.Options.DependencyType.ParentChild && e.SuccessorId == command.SuccessorId, ct);
    protected override Exception CreateException(string message) => new DomainLegalityException(message);
}

/// <summary>已完成的任务不能再增加子任务。</summary>
public sealed class AddTodoDependencyParentNotCompletedValidator(AqLife.Application.Abstractions.Persistence.Modules.IPlanPersistence persistence) : AbstractValidator<AddTodoDependencyCommand>
{
    protected override string ErrorMessage { init; get; } = "已完成的父任务不能再添加子任务";
    protected override async Task<bool> IsValidAsync(AddTodoDependencyCommand command, CancellationToken ct)
        => command.Type != AqLife.Shared.Options.DependencyType.ParentChild
            || await persistence.Todos.AnyAsync(e => e.UID == command.PredecessorId && e.Status != AqLife.Shared.Options.TodoStatus.Completed, ct);
    protected override Exception CreateException(string message) => new DomainLegalityException(message);
}
