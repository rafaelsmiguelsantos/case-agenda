using Agenda.Application.Ports;
using Agenda.Domain.Contacts;
using Agenda.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Agenda.Infrastructure.Persistence;

/// <summary>
/// Brings the schema up to date at startup and, when asked, plants a demo owner
/// with a handful of contacts so the SPA has something to show on a fresh clone.
/// </summary>
public sealed class DatabaseInitializer(
    AgendaDbContext dbContext,
    IPasswordHasher passwordHasher,
    IClock clock,
    ILogger<DatabaseInitializer> logger)
{
    public const string DemoEmail = "demo@agenda.dev";
    public const string DemoPassword = "agenda123";

    public async Task MigrateAsync(CancellationToken cancellationToken = default)
    {
        if (dbContext.Database.ProviderName?.Contains("Sqlite", StringComparison.Ordinal) == true
            && !dbContext.Database.GetMigrations().Any())
        {
            // No migrations in the assembly (test host): create the schema from
            // the model instead so the suite does not depend on migration files.
            await dbContext.Database.EnsureCreatedAsync(cancellationToken);
            return;
        }

        await dbContext.Database.MigrateAsync(cancellationToken);
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (await dbContext.Users.AnyAsync(cancellationToken))
        {
            return;
        }

        var owner = User.Register(
            "Demo User",
            DemoEmail,
            DemoPassword,
            passwordHasher.Hash,
            clock.UtcNow);

        dbContext.Users.Add(owner);

        foreach (var seed in DemoContacts)
        {
            dbContext.Contacts.Add(Contact.Create(
                owner.Id,
                seed.Name,
                seed.Email,
                seed.Phone,
                seed.Category,
                seed.BirthDate,
                seed.Notes,
                seed.IsFavorite,
                clock.UtcNow));
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        // The seeded aggregates raised creation events that nobody should
        // broadcast: this is fixture data, not a user action.
        dbContext.CollectDomainEvents();

        logger.LogInformation(
            "Seeded demo owner {Email} with {Count} contacts.",
            DemoEmail,
            DemoContacts.Length);
    }

    private static readonly SeedContact[] DemoContacts =
    [
        new("Ana Beatriz Moraes", "ana.moraes@example.com", "11987654321", ContactCategory.Work,
            new DateOnly(1991, 4, 12), "Product owner on the billing squad.", true),
        new("Bruno Carvalho", "bruno.carvalho@example.com", "21998877665", ContactCategory.Personal,
            new DateOnly(1988, 11, 3), null, false),
        new("Camila Nogueira", "camila.nogueira@example.com", "4133224455", ContactCategory.Supplier,
            null, "Office supplies, invoices every 30 days.", false),
        new("Diego Fonseca", "diego.fonseca@example.com", "31991122334", ContactCategory.Family,
            new DateOnly(1979, 7, 25), "Cousin. Calls on weekends.", true),
        new("Eduarda Lins", "eduarda.lins@example.com", "8532114477", ContactCategory.Work,
            new DateOnly(1995, 1, 30), null, false),
        new("Felipe Andrade", "felipe.andrade@example.com", "51993344556", ContactCategory.Other,
            null, null, false),
    ];

    private sealed record SeedContact(
        string Name,
        string Email,
        string Phone,
        ContactCategory Category,
        DateOnly? BirthDate,
        string? Notes,
        bool IsFavorite);
}
