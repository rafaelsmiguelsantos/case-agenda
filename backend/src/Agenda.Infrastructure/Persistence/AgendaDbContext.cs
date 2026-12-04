using Agenda.Domain.Common;
using Agenda.Domain.Contacts;
using Agenda.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Agenda.Infrastructure.Persistence;

/// <summary>
/// EF Core adapter for the write side. The mapping lives in
/// <c>Persistence/Configurations</c> so the aggregates stay free of attributes.
/// </summary>
public sealed class AgendaDbContext(DbContextOptions<AgendaDbContext> options) : DbContext(options)
{
    public DbSet<Contact> Contacts => Set<Contact>();

    public DbSet<User> Users => Set<User>();

    /// <summary>Events raised by the aggregates tracked in this unit of work.</summary>
    public IReadOnlyCollection<IDomainEvent> CollectDomainEvents()
    {
        var aggregates = ChangeTracker
            .Entries<AggregateRoot>()
            .Where(entry => entry.Entity.DomainEvents.Count > 0)
            .Select(entry => entry.Entity)
            .ToArray();

        var events = aggregates.SelectMany(aggregate => aggregate.DomainEvents).ToArray();

        foreach (var aggregate in aggregates)
        {
            aggregate.ClearDomainEvents();
        }

        return events;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AgendaDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
