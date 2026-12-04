using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Agenda.Api.IntegrationTests.Infrastructure;

namespace Agenda.Api.IntegrationTests;

public sealed class AuthEndpointsTests(AgendaApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task Register_then_login_returns_a_usable_token()
    {
        var client = Factory.CreateClient();
        var email = $"user-{Guid.NewGuid():N}@agenda.dev";

        var registerResponse = await client.PostAsJsonAsync("/api/auth/register", new
        {
            displayName = "New Owner",
            email,
            password = "agenda123",
        });

        registerResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = email.ToUpperInvariant(),
            password = "agenda123",
        });

        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var auth = await loginResponse.Content.ReadFromJsonAsync<AgendaApiFactory.AuthResponse>();
        auth!.AccessToken.Should().NotBeNullOrWhiteSpace();
        auth.Email.Should().Be(email.ToLowerInvariant());

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", auth.AccessToken);

        (await client.GetAsync("/api/auth/me")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Register_rejects_an_email_that_is_already_taken()
    {
        var client = Factory.CreateClient();
        var email = $"taken-{Guid.NewGuid():N}@agenda.dev";

        await client.PostAsJsonAsync("/api/auth/register", new
        {
            displayName = "First Owner",
            email,
            password = "agenda123",
        });

        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            displayName = "Second Owner",
            email,
            password = "agenda123",
        });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadFromJsonAsync<ProblemResponse>())!.Code.Should().Be("BR-16");
    }

    [Theory]
    [InlineData("short1")]
    [InlineData("nodigitshere")]
    [InlineData("12345678")]
    public async Task Register_enforces_password_strength(string password)
    {
        var response = await Factory.CreateClient().PostAsJsonAsync("/api/auth/register", new
        {
            displayName = "Weak Password Owner",
            email = $"weak-{Guid.NewGuid():N}@agenda.dev",
            password,
        });

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Login_answers_the_same_way_for_an_unknown_account_and_a_wrong_password()
    {
        var client = Factory.CreateClient();
        var email = $"known-{Guid.NewGuid():N}@agenda.dev";

        await client.PostAsJsonAsync("/api/auth/register", new
        {
            displayName = "Known Owner",
            email,
            password = "agenda123",
        });

        var wrongPassword = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email,
            password = "wrong-password-1",
        });

        var unknownAccount = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = $"ghost-{Guid.NewGuid():N}@agenda.dev",
            password = "agenda123",
        });

        wrongPassword.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        unknownAccount.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var first = await wrongPassword.Content.ReadFromJsonAsync<ProblemResponse>();
        var second = await unknownAccount.Content.ReadFromJsonAsync<ProblemResponse>();

        first!.Detail.Should().Be(second!.Detail);
        first.Code.Should().Be("auth.invalid-credentials");
    }

    [Theory]
    [InlineData("/api/contacts")]
    [InlineData("/api/contacts/stats")]
    [InlineData("/api/auth/me")]
    public async Task The_agenda_is_closed_to_anonymous_callers(string path)
    {
        var response = await Factory.CreateClient().GetAsync(path);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task A_forged_token_is_refused()
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiJmb3JnZWQifQ.not-a-valid-signature");

        (await client.GetAsync("/api/contacts")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
