using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Agenda.Api.IntegrationTests.Infrastructure;

/// <summary>
/// Boots the real API — real pipeline, real EF Core, real Dapper, real JWT —
/// against a private in-memory SQLite database. Nothing is stubbed, so these
/// tests also cover the hand written SQL and the EF mapping.
/// <para>
/// A shared-cache in-memory database only lives as long as one connection to it
/// is open, which is why the factory holds one for its whole lifetime.
/// </para>
/// </summary>
public sealed class AgendaApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString =
        $"Data Source=agenda-tests-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";

    private readonly SqliteConnection _keepAlive;

    public AgendaApiFactory()
    {
        _keepAlive = new SqliteConnection(_connectionString);
        _keepAlive.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:Agenda"] = _connectionString,

                // Each test creates exactly the data it needs.
                ["Database:SeedDemoData"] = "false",

                ["Jwt:Issuer"] = "agenda-api-tests",
                ["Jwt:Audience"] = "agenda-spa-tests",
                ["Jwt:SigningKey"] = "integration-tests-signing-key-with-enough-length",
                ["Jwt:AccessTokenMinutes"] = "30",

                ["RabbitMq:Enabled"] = "false",
            }));

        builder.ConfigureLogging(logging => logging.SetMinimumLevel(LogLevel.Warning));
    }

    /// <summary>Registers a fresh owner and returns a client already carrying its token.</summary>
    public async Task<HttpClient> CreateOwnerClientAsync(string? email = null)
    {
        var client = CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            displayName = "Test Owner",
            email = email ?? $"owner-{Guid.NewGuid():N}@agenda.dev",
            password = "agenda123",
        });

        response.EnsureSuccessStatusCode();

        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>()
                   ?? throw new InvalidOperationException("The register endpoint returned no body.");

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", auth.AccessToken);

        return client;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _keepAlive.Dispose();
        }

        base.Dispose(disposing);
    }

    public sealed record AuthResponse(Guid UserId, string DisplayName, string Email, string AccessToken);
}

/// <summary>One API host and one database per test class.</summary>
public abstract class ApiTestBase : IClassFixture<AgendaApiFactory>
{
    protected ApiTestBase(AgendaApiFactory factory) => Factory = factory;

    protected AgendaApiFactory Factory { get; }
}
