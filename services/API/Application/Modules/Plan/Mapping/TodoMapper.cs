using Core.Search;
using AqLife.Application.Abstractions.Mapping;
using AqLife.Application.Abstractions.Search;
using AqLife.Domain.Entities.DevPlan;
using AqLife.Shared.Options;
using Riok.Mapperly.Abstractions;
using AqLife.Application.Plan.Todo;

namespace Plan.Todo
{
    [Mapper]
    public sealed partial class TodoMapper :
        IViewMapper<TodoEntity, TodoDto>,
        ICreateMapper<TodoEntity, CreateTodoCommand>,
        ICreateMapper<TodoDependencyEntity, AddTodoDependencyCommand>,
        IViewMapper<TodoDependencyEntity, TodoDependencyDto>,
        IBaseEntityMapper<RoadmapNodeLayoutEntity, SaveRoadmapNodeLayoutCommand>,
        IViewMapper<RoadmapNodeLayoutEntity, RoadmapNodeLayoutDto>,
        IViewMapper<DevelopmentPlanEntity, TodoRoadmapDto>,
        ISearchMapper<TodoQuery, PageResult<TodoDto>, TodoSearchCriteria>
    {
        [MapperIgnoreSource(nameof(TodoQuery.Page))]
        [MapperIgnoreSource(nameof(TodoQuery.PageSize))]
        [MapProperty(nameof(TodoQuery.Title), nameof(TodoSearchCriteria.Keyword))]
        public partial TodoSearchCriteria ToCriteria(TodoQuery query);

        [MapProperty(nameof(TodoEntity.Status), nameof(TodoDto.Status))]
        [MapProperty(nameof(TodoEntity.IncomingDependencies), nameof(TodoDto.PredecessorIds), Use = nameof(MapToPredecessorIds))]
        [MapProperty(nameof(TodoEntity.IncomingDependencies), nameof(TodoDto.IsBlocked))]
        [MapProperty(nameof(TodoEntity.IncomingDependencies), nameof(TodoDto.IncompleteDependencyCount), Use = nameof(ConvertToDependencyCount))]
        [MapProperty(nameof(TodoEntity.IncomingDependencies), nameof(TodoDto.uncompletedDependencyCount),Use = nameof(ConvertToUncompletedDependencyCount))]
        [MapperIgnoreSource(nameof(TodoEntity.LayoutEntity))]
        [MapperIgnoreSource(nameof(TodoEntity.Plan))]
        [MapperIgnoreSource(nameof(TodoEntity.OutgoingDependencies))]
        public partial TodoDto ToDto(TodoEntity source);

        public static string Convert(TodoStatus status) => status.ToString();

        private static bool IsBlocked(TodoDependencyEntity? todoDependency)
            => todoDependency is { Type: DependencyType.Prerequisite } && todoDependency.PredecessorTodo.Status != TodoStatus.Completed;

        public static bool Convert(ICollection<TodoDependencyEntity> todoDependencies)
            => todoDependencies.Any(IsBlocked); // 仅普通前置依赖未完成时视为阻塞

        public static int ConvertToDependencyCount(ICollection<TodoDependencyEntity> todoDependencies)
            => todoDependencies.Count(e => e.Type == DependencyType.Prerequisite);

        public static int ConvertToUncompletedDependencyCount(ICollection<TodoDependencyEntity> todoDependencies)
            => todoDependencies.Count(IsBlocked);

        /// <summary>
        /// 主用于 返回 incomingDependencies 的 PredecessorId
        /// </summary>
        /// <param name="incomingDependencies"></param>
        /// <returns></returns>
        public static IReadOnlyCollection<Guid> MapToPredecessorIds(ICollection<TodoDependencyEntity> incomingDependencies)
            => [.. incomingDependencies.Where(x => x.Type == DependencyType.Prerequisite).Select(x => x.PredecessorId)];

        public static IReadOnlyCollection<Guid> MapToSuccessorIds(ICollection<TodoDependencyEntity> outgoingDependencies)
            => [.. outgoingDependencies.Select(x => x.SuccessorId)];


        [MapperIgnoreTarget(nameof(TodoEntity.UID))]
        [MapperIgnoreTarget(nameof(TodoEntity.CreatedAt))]
        [MapperIgnoreTarget(nameof(TodoEntity.UpdatedAt))]
        [MapperIgnoreTarget(nameof(TodoEntity.CompletedAt))]
        [MapperIgnoreTarget(nameof(TodoEntity.IsArchived))]
        [MapperIgnoreTarget(nameof(TodoEntity.Status))]
        [MapperIgnoreTarget(nameof(TodoEntity.IncomingDependencies))]
        [MapperIgnoreTarget(nameof(TodoEntity.OutgoingDependencies))]
        [MapperIgnoreTarget(nameof(TodoEntity.LayoutEntity))]
        [MapperIgnoreTarget(nameof(TodoEntity.Plan))]
        public partial TodoEntity ToEntity(CreateTodoCommand command);

        // 依赖实体的端点 ID 由领域构造函数写入私有 setter；
        // 不能依赖 Mapperly 对私有 setter 的映射，否则可能落成 Guid.Empty 并触发外键异常。
        public TodoDependencyEntity ToEntity(AddTodoDependencyCommand command)
            => new(command.PlanId, command.PredecessorId, command.SuccessorId, command.Type);

        [MapperIgnoreSource(nameof(TodoDependencyEntity.PlanId))]
        [MapperIgnoreSource(nameof(TodoDependencyEntity.PredecessorTodo))]
        [MapperIgnoreSource(nameof(TodoDependencyEntity.SuccessorTodo))]
        public partial TodoDependencyDto ToDto(TodoDependencyEntity source);


        [MapProperty(nameof(SaveRoadmapNodeLayoutCommand.TodoId), nameof(RoadmapNodeLayoutEntity.UID))]
        [MapperIgnoreTarget(nameof(RoadmapNodeLayoutEntity.UpdatedAt))]
        public partial RoadmapNodeLayoutEntity ToEntity(SaveRoadmapNodeLayoutCommand command);

        [MapProperty(nameof(RoadmapNodeLayoutEntity.UID), nameof(RoadmapNodeLayoutDto.TodoId))]
        [MapperIgnoreSource(nameof(RoadmapNodeLayoutEntity.PlanId))]
        public partial RoadmapNodeLayoutDto ToDto(RoadmapNodeLayoutEntity source);

        [MapperIgnoreSource(nameof(DevelopmentPlanEntity.Description))]
        [MapperIgnoreSource(nameof(DevelopmentPlanEntity.IsArchived))]
        [MapperIgnoreSource(nameof(DevelopmentPlanEntity.CreatedAt))]
        [MapperIgnoreSource(nameof(DevelopmentPlanEntity.UpdatedAt))]
        [MapperIgnoreSource(nameof(DevelopmentPlanEntity.Name))]
        [MapProperty(nameof(DevelopmentPlanEntity.UID), nameof(TodoRoadmapDto.PlanId))]
        [MapProperty(nameof(DevelopmentPlanEntity.Todos), nameof(TodoRoadmapDto.Nodes), Use = nameof(MapToTodoDto))]
        [MapProperty(nameof(DevelopmentPlanEntity.Todos), nameof(TodoRoadmapDto.Layouts), Use = nameof(MapToLayoutDto))]
        [MapProperty(nameof(DevelopmentPlanEntity.Todos), nameof(TodoRoadmapDto.Dependencies), Use = nameof(MapToDependencyDto))]
        public partial TodoRoadmapDto ToDto(DevelopmentPlanEntity source);


        public IReadOnlyList<TodoDto> MapToTodoDto(ICollection<TodoEntity> source) => [.. source.Select(this.ToDto)];
        public IReadOnlyList<RoadmapNodeLayoutDto> MapToLayoutDto(ICollection<TodoEntity> source) => source.Count == 0 ? [] : [.. source.Select(e => this.ToDto(e.LayoutEntity))];// B02 问题待定
        public IReadOnlyList<TodoDependencyDto> MapToDependencyDto(ICollection<TodoEntity> source) => [.. source.SelectMany(e => e.IncomingDependencies.Select(this.ToDto))];
    }
}