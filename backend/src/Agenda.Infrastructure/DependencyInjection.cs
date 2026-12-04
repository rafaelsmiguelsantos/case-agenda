using Agenda.Application.Ports;
using Agenda.Infrastructure.Messaging;
using Agenda.Infrastructure.Persistence;
using Agenda.Infrastructure.Persistence.ReadModel;
using Agenda.Infrastructure.Persistence.Repositories;
using Agenda.Infrastructure.Security;
using Agenda.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Agenda.Infrastructure;

/// <summary>
/// Composition root of the driven adapters. This is the only place in the
/// solution that knows which concrete technology sits behind each port, which is
/// what lets the application layer be tested without any of it.
/// </summary>
public static class DependencyInjection
{
    public const string ConnectionStringName = "Agenda";

    public const string DefaultConnectionString = "Data Source=agenda.db";

    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddPersistence();
        services.AddSecurity(configuration);
        services.AddMessaging(configuration);

        services.AddSingleton<IClock, SystemClock>();

        return services;
    }

    /// <summary>
    /// The connection string is resolved from the container, not captured here,
    /// so a host that adds configuration after this call — the integration tests,
    /// a container with environment variables — still wins.
    /// </summary>
    private static IServiceCollection AddPersistence(this IServiceCollection services)
    {
        services.AddDbContext<AgendaDbContext>((provider, options) => options
            .UseSqlite(ConnectionStringFrom(provider))
            .EnableDetailedErrors());

        // Dapper reads go through their own connection, independent of the
        // EF Core change tracker.
        services.AddSingleton<IDbConnectionFactory>(provider =>
            new SqliteConnectionFactory(ConnectionStringFrom(provider)));

        services.AddScoped<IContactRepository, ContactRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IContactReadRepository, DapperContactReadRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<DatabaseInitializer>();

        return services;
    }

    private static string ConnectionStringFrom(IServiceProvider provider) =>
        provider.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionStringName)
        ?? DefaultConnectionString;

    private static IServiceCollection AddSecurity(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<IAccessTokenIssuer, JwtAccessTokenIssuer>();

        return services;
    }

    /// <summary>
    /// Messaging is opt-in. Both adapters are registered and the port is bound to
    /// one of them when it is first resolved, so the choice follows the final
    /// configuration instead of whatever was known at registration time.
    /// </summary>
    private static IServiceCollection AddMessaging(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<RabbitMqOptions>()
            .Bind(configuration.GetSection(RabbitMqOptions.SectionName))
            .ValidateOnStart();

        services.AddSingleton<RabbitMqEventPublisher>();
        services.AddSingleton<NullEventPublisher>();

        services.AddSingleton<IEventPublisher>(provider =>
            provider.GetRequiredService<IOptions<RabbitMqOptions>>().Value.Enabled
                ? provider.GetRequiredService<RabbitMqEventPublisher>()
                : provider.GetRequiredService<NullEventPublisher>());

        return services;
    }
}
