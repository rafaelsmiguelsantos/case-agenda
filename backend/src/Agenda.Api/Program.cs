using System.Text.Json.Serialization;
using Agenda.Api.Configuration;
using Agenda.Api.Middleware;
using Agenda.Api.Security;
using Agenda.Application;
using Agenda.Application.Ports;
using Agenda.Infrastructure;
using Agenda.Infrastructure.Persistence;

namespace Agenda.Api;

/// <summary>
/// Entry point of the driving adapter. It wires the three rings together and
/// nothing else: no business decision is taken in this file.
/// </summary>
public class Program
{
    // Not static: the integration tests use this type as the entry point of
    // WebApplicationFactory<Program>, which requires a non-static class.
    private Program()
    {
    }

    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services
            .AddApplication()
            .AddInfrastructure(builder.Configuration);

        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();

        builder.Services
            .AddControllers()
            .AddJsonOptions(options =>
            {
                // Nulls are written out on purpose: an absent property and a
                // property that is null mean different things to a typed client,
                // and the SPA's contract assumes every field is always present.
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
            });

        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

        builder.Services
            .AddJwtAuthentication()
            .AddSpaCors()
            .AddSwagger();

        builder.Services.AddHealthChecks();

        var app = builder.Build();

        await app.InitializeDatabaseAsync();

        app.UseExceptionHandler();
        app.UseSwaggerUi();
        app.UseCors(CorsSetup.PolicyName);
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapControllers();
        app.MapHealthChecks("/health");
        app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

        await app.RunAsync();
    }
}

/// <summary>Startup chores that belong to the host, not to a use case.</summary>
internal static class DatabaseStartupExtensions
{
    /// <summary>
    /// Applies the schema and, when <c>Database:SeedDemoData</c> is on, plants the
    /// demo owner. Startup fails loudly if the database cannot be reached.
    /// </summary>
    internal static async Task InitializeDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();

        await initializer.MigrateAsync();

        if (app.Configuration.GetValue("Database:SeedDemoData", true))
        {
            await initializer.SeedAsync();
        }
    }
}
