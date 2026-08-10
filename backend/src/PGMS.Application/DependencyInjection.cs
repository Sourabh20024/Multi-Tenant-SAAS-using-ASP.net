using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using PGMS.Application.Common.Behaviors;

namespace PGMS.Application;

/// <summary>
/// Central place to register all Application layer services into the DI container.
/// Called from the API host's Program.cs via builder.Services.AddApplication().
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        // MediatR — registers all IRequestHandler<,> implementations found in this assembly
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);

            // Pipeline behaviors execute in registration order — ordering matters
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(PerformanceBehavior<,>));
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(AuthorizationBehavior<,>));
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        });

        // FluentValidation — registers all IValidator<T> implementations in this assembly
        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

        // AutoMapper — registers all Profile subclasses in this assembly
        services.AddAutoMapper(assembly);

        return services;
    }
}
