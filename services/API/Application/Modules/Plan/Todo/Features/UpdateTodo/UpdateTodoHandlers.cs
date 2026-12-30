using AqLife.Application.Abstractions.Persistence.Modules;
using AqLife.Application.Plan.Todo;
using AqLife.Domain.Entities.DevPlan;
using AqLife.Shared.Options;
using MediatR;
using Microsoft.EntityFrameworkCore;
namespace AqLife.Application.Plan.Todo.Handler;

public sealed class UpdateTodoDetailsCommandHandler(IPlanPersistence persistence) : IRequestHandler<UpdateTodoCommand, Guid>
{
    public async Task<Guid> Handle(UpdateTodoCommand command, CancellationToken ct)
    {
        var t = await persistence.Todos.FirstAsync(x => x.UID == command.UID, ct);
        t.UpdateDetails(command.Title, command.Description ?? t.Description, command.SortOrder);
        return t.UID;
    }
}

public sealed class UpdateTodoStatusCommandHandler(IPlanPersistence persistence) : IRequestHandler<UpdateTodoStatusCommand, Guid>
{
    public async Task<Guid> Handle(UpdateTodoStatusCommand command, CancellationToken ct)
    {
        var t = await persistence.Todos.FirstAsync(x => x.UID == command.UID, ct);
        var shouldCascadeAbandon = command.Status == TodoStatus.Abandoned && t.Status != TodoStatus.Abandoned;
        t.SetStatus(command.Status);
        if (shouldCascadeAbandon)
        {
            var descendants = await TodoHierarchyTraversal.GetDescendantsAsync(persistence, t.PlanId, t.UID, ct);
            foreach (var descendant in descendants.Where(x => !x.IsArchived))
                descendant.SetStatus(TodoStatus.Abandoned);
        }
        return t.UID;
    }
}

public sealed class RestoreTodoCommandHandler(IPlanPersistence persistence) : IRequestHandler<RestoreTodoCommand, Guid>
{
    public async Task<Guid> Handle(RestoreTodoCommand q, CancellationToken ct)
    {
        var t = await persistence.Todos.FirstAsync(x => x.UID == q.UID, ct);
        t.Restore();
        var descendants = await TodoHierarchyTraversal.GetDescendantsAsync(persistence, t.PlanId, t.UID, ct);
        foreach (var descendant in descendants.Where(x => x.IsArchived))
            descendant.Restore();
        return t.UID;
    }
}

public sealed class ArchiveTodoCommandHandler(IPlanPersistence persistence) : IRequestHandler<ArchiveTodoCommand, Guid>
{
    public async Task<Guid> Handle(ArchiveTodoCommand q, CancellationToken ct)
    {
        var t = await persistence.Todos.FirstAsync(x => x.UID == q.UID, ct);
        t.Archive();
        var descendants = await TodoHierarchyTraversal.GetDescendantsAsync(persistence, t.PlanId, t.UID, ct);
        foreach (var descendant in descendants)
            descendant.Archive();
        return t.UID;
    }
}


internal static class TodoHierarchyTraversal
{
    public static async Task<List<TodoEntity>> GetDescendantsAsync(IPlanPersistence persistence, Guid planId, Guid rootId, CancellationToken ct)
    {
        var visited = new HashSet<Guid> { rootId };
        var frontier = new List<Guid> { rootId };
        while (frontier.Count > 0)
        {
            var childIds = await persistence.TodoDependencies
                .Where(edge => edge.PlanId == planId && edge.Type == DependencyType.ParentChild && frontier.Contains(edge.PredecessorId))
                .Select(edge => edge.SuccessorId)
                .ToListAsync(ct);
            frontier = childIds.Where(visited.Add).ToList();
        }

        var descendantIds = visited.Where(id => id != rootId).ToArray();
        return descendantIds.Length == 0
            ? []
            : await persistence.Todos.Where(todo => descendantIds.Contains(todo.UID)).ToListAsync(ct);
    }
}
