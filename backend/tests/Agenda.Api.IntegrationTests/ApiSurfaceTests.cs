using System.Net;
using Agenda.Api.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Agenda.Api.IntegrationTests;

/// <summary>Guards the operational surface the reviewer and the SPA rely on.</summary>
public sealed class ApiSurfaceTests(AgendaApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task Health_endpoint_answers()
    {
        var response = await Factory.CreateClient().GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Swagger_document_is_generated_and_describes_the_endpoints()
    {
        var response = await Factory.CreateClient().GetAsync("/swagger/v1/swagger.json");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var document = await response.Content.ReadAsStringAsync();

        document.Should().Contain("/api/contacts");
        document.Should().Contain("/api/auth/login");
        document.Should().Contain("\"bearerFormat\": \"JWT\"");
    }

    [Fact]
    public async Task The_root_redirects_to_swagger()
    {
        using var client = Factory.CreateClient(
            new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await client.GetAsync("/");

        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.ToString().Should().Be("/swagger");
    }
}
