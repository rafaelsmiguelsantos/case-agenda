using Microsoft.OpenApi;

namespace Agenda.Api.Configuration;

/// <summary>Swagger/OpenAPI registration, including the bearer scheme.</summary>
internal static class SwaggerSetup
{
    private const string SecuritySchemeId = "Bearer";

    public static IServiceCollection AddSwagger(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();

        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Agenda API",
                Version = "v1",
                Description = """
                    CRUD for a personal contact agenda, built with clean/hexagonal
                    architecture and CQRS.

                    Every error response is an RFC 7807 problem document whose `code`
                    extension carries the identifier of the business rule that fired
                    (see `docs/business-rules.md`).

                    Sign in with the seeded demo account `demo@agenda.dev` /
                    `agenda123`, then press **Authorize** and paste the token.
                    """,
                Contact = new OpenApiContact { Name = "Agenda case study" },
            });

            options.AddSecurityDefinition(SecuritySchemeId, new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Paste only the token returned by /api/auth/login.",
            });

            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(SecuritySchemeId, document)] = [],
            });

            options.SupportNonNullableReferenceTypes();
            options.CustomSchemaIds(type => type.FullName?.Replace('+', '.'));

            var xmlPath = Path.Combine(AppContext.BaseDirectory, "Agenda.Api.xml");
            if (File.Exists(xmlPath))
            {
                options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
            }
        });

        return services;
    }

    public static WebApplication UseSwaggerUi(this WebApplication app)
    {
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "Agenda API v1");
            options.DocumentTitle = "Agenda API";
            options.DisplayRequestDuration();
        });

        return app;
    }
}
