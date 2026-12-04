using System.Net;
using System.Net.Http.Json;
using Agenda.Api.IntegrationTests.Infrastructure;

namespace Agenda.Api.IntegrationTests;

/// <summary>End to end coverage of the CRUD surface through HTTP.</summary>
public sealed class ContactsEndpointsTests(AgendaApiFactory factory) : ApiTestBase(factory)
{
    private static object AContact(
        string name = "Ana Beatriz Moraes",
        string? email = null,
        string? phone = null,
        string category = "Work",
        string? birthDate = "1991-04-12",
        string? notes = "Billing squad.",
        bool isFavorite = false) => new
    {
        name,
        email = email ?? $"ana-{Guid.NewGuid():N}@example.com",
        phone = phone ?? RandomMobile(),
        category,
        birthDate,
        notes,
        isFavorite,
    };

    private static string RandomMobile() => $"119{Random.Shared.Next(10_000_000, 99_999_999)}";

    [Fact]
    public async Task Full_lifecycle_of_a_contact()
    {
        var client = await Factory.CreateOwnerClientAsync();

        // Create
        var createResponse = await client.PostAsJsonAsync(
            "/api/contacts",
            AContact(name: "  ana   beatriz moraes ", email: "ANA.Moraes@Example.com",
                phone: "+55 (11) 3030-4040", category: "Supplier"));

        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        createResponse.Headers.Location.Should().NotBeNull();

        var created = await createResponse.Content.ReadFromJsonAsync<ContactResponse>();
        created!.Name.Should().Be("ana beatriz moraes");
        created.Email.Should().Be("ana.moraes@example.com");
        created.Phone.Should().Be("1130304040");
        created.PhoneFormatted.Should().Be("(11) 3030-4040");
        created.PhoneLineType.Should().Be("Landline");
        created.CategoryName.Should().Be("Supplier");
        created.Initials.Should().Be("AM");

        // Read back through the Dapper read model
        var fetched = await client.GetFromJsonAsync<ContactResponse>($"/api/contacts/{created.Id}");
        fetched!.Should().BeEquivalentTo(created);

        // Update
        var updateResponse = await client.PutAsJsonAsync($"/api/contacts/{created.Id}", new
        {
            name = "Ana B. Moraes",
            email = "ana.b@example.com",
            phone = "11987654321",
            category = "Family",
            birthDate = "1991-04-12",
            notes = (string?)null,
        });

        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await updateResponse.Content.ReadFromJsonAsync<ContactResponse>();
        updated!.Name.Should().Be("Ana B. Moraes");
        updated.PhoneLineType.Should().Be("Mobile");
        updated.CategoryName.Should().Be("Family");
        updated.Notes.Should().BeNull();

        // Favourite
        var favoriteResponse = await client.PatchAsJsonAsync(
            $"/api/contacts/{created.Id}/favorite", new { isFavorite = true });

        favoriteResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        (await favoriteResponse.Content.ReadFromJsonAsync<ContactResponse>())!
            .IsFavorite.Should().BeTrue();

        // Soft delete
        var deleteResponse = await client.DeleteAsync($"/api/contacts/{created.Id}");
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await client.GetAsync($"/api/contacts/{created.Id}")).StatusCode
            .Should().Be(HttpStatusCode.NotFound);

        var bin = await client.GetFromJsonAsync<PagedResponse<ContactResponse>>(
            "/api/contacts?deletedOnly=true");
        bin!.Items.Should().ContainSingle(c => c.Id == created.Id);

        // Restore
        var restoreResponse = await client.PostAsync($"/api/contacts/{created.Id}/restore", null);
        restoreResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        (await client.GetAsync($"/api/contacts/{created.Id}")).StatusCode
            .Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Rejects_a_duplicated_email_with_409_and_the_rule_code()
    {
        var client = await Factory.CreateOwnerClientAsync();
        var email = $"dup-{Guid.NewGuid():N}@example.com";

        (await client.PostAsJsonAsync("/api/contacts", AContact(email: email)))
            .StatusCode.Should().Be(HttpStatusCode.Created);

        var response = await client.PostAsJsonAsync(
            "/api/contacts", AContact(name: "Another Person", email: email));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var problem = await response.Content.ReadFromJsonAsync<ProblemResponse>();
        problem!.Code.Should().Be("BR-04");
        problem.Detail.Should().Contain(email);
    }

    [Fact]
    public async Task Rejects_a_duplicated_phone_with_409_and_the_rule_code()
    {
        var client = await Factory.CreateOwnerClientAsync();
        var phone = RandomMobile();

        await client.PostAsJsonAsync("/api/contacts", AContact(phone: phone));

        var response = await client.PostAsJsonAsync(
            "/api/contacts", AContact(name: "Another Person", phone: phone));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadFromJsonAsync<ProblemResponse>())!.Code.Should().Be("BR-05");
    }

    [Fact]
    public async Task Reports_field_level_validation_errors_as_422()
    {
        var client = await Factory.CreateOwnerClientAsync();

        var response = await client.PostAsJsonAsync("/api/contacts", new
        {
            name = "A",
            email = "not-an-email",
            phone = "123",
            category = "Work",
        });

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);

        var problem = await response.Content.ReadFromJsonAsync<ProblemResponse>();
        problem!.Errors.Should().ContainKeys("Name", "Email", "Phone");
        problem.Code.Should().Be("request.invalid");
    }

    [Fact]
    public async Task Reports_a_domain_rule_that_validation_cannot_express_as_400()
    {
        var client = await Factory.CreateOwnerClientAsync();

        var response = await client.PostAsJsonAsync(
            "/api/contacts", AContact(birthDate: "2099-01-01"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadFromJsonAsync<ProblemResponse>())!.Code.Should().Be("BR-07");
    }

    [Fact]
    public async Task One_owner_cannot_see_or_touch_another_owners_contact()
    {
        var alice = await Factory.CreateOwnerClientAsync();
        var bob = await Factory.CreateOwnerClientAsync();

        var created = await (await alice.PostAsJsonAsync("/api/contacts", AContact()))
            .Content.ReadFromJsonAsync<ContactResponse>();

        (await bob.GetAsync($"/api/contacts/{created!.Id}")).StatusCode
            .Should().Be(HttpStatusCode.NotFound);
        (await bob.DeleteAsync($"/api/contacts/{created.Id}")).StatusCode
            .Should().Be(HttpStatusCode.NotFound);

        var bobsList = await bob.GetFromJsonAsync<PagedResponse<ContactResponse>>("/api/contacts");
        bobsList!.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Search_matches_name_email_and_phone_digits()
    {
        var client = await Factory.CreateOwnerClientAsync();

        await client.PostAsJsonAsync("/api/contacts", AContact(
            name: "Zoraide Quental", email: "zoraide@example.com", phone: "11955554444"));

        (await Search(client, "zoraide")).Items.Should().ContainSingle();
        (await Search(client, "ZORAIDE")).Items.Should().ContainSingle();
        (await Search(client, "zoraide@example")).Items.Should().ContainSingle();
        (await Search(client, "95555")).Items.Should().ContainSingle();
        (await Search(client, "nothing-matches-this")).Items.Should().BeEmpty();
    }

    [Fact]
    public async Task List_pages_sorts_and_filters()
    {
        var client = await Factory.CreateOwnerClientAsync();

        foreach (var name in new[] { "Carla Dias", "Bruno Lima", "Alice Prado" })
        {
            await client.PostAsJsonAsync("/api/contacts", AContact(
                name: name, category: name.StartsWith('A') ? "Family" : "Work"));
        }

        var firstPage = await client.GetFromJsonAsync<PagedResponse<ContactResponse>>(
            "/api/contacts?page=1&pageSize=2&sortBy=Name");

        firstPage!.Items.Should().HaveCount(2);
        firstPage.TotalItems.Should().Be(3);
        firstPage.TotalPages.Should().Be(2);
        firstPage.Items.Select(c => c.Name).Should().ContainInOrder("Alice Prado", "Bruno Lima");

        var descending = await client.GetFromJsonAsync<PagedResponse<ContactResponse>>(
            "/api/contacts?sortBy=Name&descending=true");
        descending!.Items[0].Name.Should().Be("Carla Dias");

        var family = await client.GetFromJsonAsync<PagedResponse<ContactResponse>>(
            "/api/contacts?category=Family");
        family!.Items.Should().ContainSingle(c => c.Name == "Alice Prado");
    }

    [Fact]
    public async Task Rejects_a_page_size_over_the_maximum()
    {
        var client = await Factory.CreateOwnerClientAsync();

        var response = await client.GetAsync("/api/contacts?pageSize=500");

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Stats_reflect_what_was_stored()
    {
        var client = await Factory.CreateOwnerClientAsync();

        await client.PostAsJsonAsync("/api/contacts", AContact(
            name: "Mobile Person", phone: "11987654321", category: "Work", isFavorite: true));
        await client.PostAsJsonAsync("/api/contacts", AContact(
            name: "Landline Person", phone: "1133224455", category: "Supplier"));

        var deleted = await (await client.PostAsJsonAsync("/api/contacts", AContact(name: "Gone Person")))
            .Content.ReadFromJsonAsync<ContactResponse>();
        await client.DeleteAsync($"/api/contacts/{deleted!.Id}");

        var stats = await client.GetFromJsonAsync<StatsResponse>("/api/contacts/stats");

        stats!.TotalContacts.Should().Be(2);
        stats.Favorites.Should().Be(1);
        stats.Mobiles.Should().Be(1);
        stats.Landlines.Should().Be(1);
        stats.DeletedRecoverable.Should().Be(1);
        stats.RemainingQuota.Should().Be(998);
        stats.ByCategory.Should().HaveCount(2);
    }

    [Fact]
    public async Task An_update_that_changes_nothing_is_accepted_and_returns_the_current_state()
    {
        var client = await Factory.CreateOwnerClientAsync();

        var created = await (await client.PostAsJsonAsync("/api/contacts", AContact(
                name: "Stable Person", notes: "unchanged")))
            .Content.ReadFromJsonAsync<ContactResponse>();

        var response = await client.PutAsJsonAsync($"/api/contacts/{created!.Id}", new
        {
            name = created.Name,
            email = created.Email,
            phone = created.Phone,
            category = created.Category,
            birthDate = created.BirthDate,
            notes = created.Notes,
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<ContactResponse>())!
            .Should().BeEquivalentTo(created);
    }

    [Fact]
    public async Task A_deleted_contact_cannot_be_deleted_twice()
    {
        var client = await Factory.CreateOwnerClientAsync();

        var created = await (await client.PostAsJsonAsync("/api/contacts", AContact()))
            .Content.ReadFromJsonAsync<ContactResponse>();

        await client.DeleteAsync($"/api/contacts/{created!.Id}");

        (await client.DeleteAsync($"/api/contacts/{created.Id}")).StatusCode
            .Should().Be(HttpStatusCode.NotFound);
    }

    private static async Task<PagedResponse<ContactResponse>> Search(HttpClient client, string term) =>
        await client.GetFromJsonAsync<PagedResponse<ContactResponse>>(
            $"/api/contacts?search={Uri.EscapeDataString(term)}")
        ?? throw new InvalidOperationException("The search endpoint returned no body.");
}
