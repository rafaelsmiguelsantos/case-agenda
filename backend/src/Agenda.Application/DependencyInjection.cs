using System.Reflection;
using Agenda.Application.Abstractions.Behaviors;
using Agenda.Application.Common.Mapping;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Agenda.Application;

/// <summary>
/// Composition root of the application layer. Everything it registers is either
/// a use case handler, a validator or a cross cutting pipeline step — never an
/// adapter, which is the infrastructure's job.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.AddMediatR(configuration =>
        {
            configuration.RegisterServicesFromAssembly(assembly);
            configuration.AddOpenBehavior(typeof(LoggingBehavior<,>));
            configuration.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);

        // AutoMapper 16 registers its maps through the configuration expression.
        services.AddAutoMapper(configuration => configuration.AddMaps(assembly));

        // Value resolvers that take dependencies are resolved from the container,
        // so they have to be registered explicitly.
        services.AddTransient<ContactAgeResolver>();

        return services;
    }
}
