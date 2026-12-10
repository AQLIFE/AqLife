using AqLife.Application.Abstractions.Pipeline.Markers;
using AqLife.Shared.Contracts;
using Core.Mappers;
using Core.Pipeline.Behaviors;
using Core.Validators;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace AqLife.Extensions.Application;

public static class ApplicationExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Register each module's own services, mappers, search strategies and module-specific validators.
        global::AqLife.Application.Application.AddApplication(services);

        services.AddScoped(typeof(PageResultMapper<,>));

        var applicationAssemblies = global::AqLife.Application.Application.Assemblies.ToArray();

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssemblies(applicationAssemblies);
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(UploadContextBehavior<,>));
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(TransactionBehavior<,>));
        });

        // The host defines global pipeline ordering; Plan owns the registration of its behavior.
        //AqLife.Application.Plan.Plan.AddPlanPipelineBehaviors(services);
        global::AqLife.Application.Application.AddApplicationPipelineBehaviors(services);

        var applicationTypes = applicationAssemblies
            .SelectMany(assembly => assembly.GetTypes())
            .ToArray();

        var validatorTypes = applicationTypes
            .Where(type => !type.IsAbstract && !type.IsInterface && !type.IsGenericTypeDefinition)
            .Where(type => type.GetInterfaces().Any(@interface =>
                @interface.IsGenericType &&
                @interface.GetGenericTypeDefinition() == typeof(IValidator<>)));

        foreach (var validatorType in validatorTypes)
        {
            foreach (var validatorInterface in validatorType.GetInterfaces()
                         .Where(@interface => @interface.IsGenericType &&
                             @interface.GetGenericTypeDefinition() == typeof(IValidator<>)))
            {
                services.AddScoped(validatorInterface, validatorType);
            }
        }

        // Commands live in their respective module assemblies, not in the marker-contract assembly.
        var commandTypes = applicationTypes
            .Where(type => !type.IsAbstract && !type.IsInterface)
            .ToArray();

        foreach (var commandType in commandTypes)
        {
            var entityMarker = commandType.GetInterfaces()
                .FirstOrDefault(@interface => @interface.IsGenericType &&
                    @interface.GetGenericTypeDefinition() == typeof(IRequireValidEntity<>));

            if (entityMarker is not null)
            {
                var entityType = entityMarker.GetGenericArguments()[0];
                var validatorType = typeof(ExistenceValidator<,>).MakeGenericType(commandType, entityType);
                services.AddScoped(typeof(IValidator<>).MakeGenericType(commandType), validatorType);
            }

            // A request may require existence checks for more than one related entity type.
            var entityCollectionMarkers = commandType.GetInterfaces()
                .Where(@interface => @interface.IsGenericType &&
                    @interface.GetGenericTypeDefinition() == typeof(IRequireValidEntities<>));

            foreach (var marker in entityCollectionMarkers)
            {
                var entityType = marker.GetGenericArguments()[0];
                var validatorType = typeof(EntitiesExistenceValidator<,>).MakeGenericType(commandType, entityType);
                services.AddScoped(typeof(IValidator<>).MakeGenericType(commandType), validatorType);
            }
        }

        return services;
    }
}