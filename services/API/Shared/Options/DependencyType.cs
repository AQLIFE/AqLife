using Swashbuckle.AspNetCore.Annotations;
using System.ComponentModel;

namespace AqLife.Shared.Options;

[SwaggerSchema("任务依赖关系类型")]
public enum DependencyType
{
    [Description("普通前置依赖")]
    Prerequisite = 0,
    [Description("父子任务关系，前置端为父任务，后置端为子任务")]
    ParentChild = 1
}
