using System.Text;
using Agenda.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Agenda.Api.Configuration;

internal static class AuthenticationSetup
{
    /// <summary>
    /// Bearer validation is configured from <see cref="JwtOptions"/> resolved from
    /// the container rather than from <see cref="IConfiguration"/> read at
    /// registration time. That keeps a single source of truth with the token
    /// issuer and lets a host (the integration tests, a container) override the
    /// settings after this method has already run.
    /// </summary>
    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services)
    {
        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        services
            .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
            {
                var options = jwt.Value;

                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = options.Issuer,
                    ValidAudience = options.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(options.SigningKey)),
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = AgendaClaimNames.Name,
                };
            });

        services.AddAuthorization();

        return services;
    }
}
