using Microsoft.AspNetCore.Cors.Infrastructure;

namespace Agenda.Api.Configuration;

internal static class CorsSetup
{
    public const string PolicyName = "agenda-spa";

    private static readonly string[] DevelopmentOrigins =
        ["http://localhost:5173", "http://localhost:4173"];

    /// <summary>
    /// Allowed origins are configuration, not code: the compose file points this
    /// at the container running the SPA. The policy is built from the container
    /// so the value is read after every configuration source has been added.
    /// </summary>
    public static IServiceCollection AddSpaCors(this IServiceCollection services)
    {
        services.AddCors();

        services.AddOptions<CorsOptions>().Configure<IConfiguration>((cors, configuration) =>
        {
            var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();

            cors.AddPolicy(PolicyName, policy => policy
                .WithOrigins(origins is { Length: > 0 } ? origins : DevelopmentOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod());
        });

        return services;
    }
}
