using Agenda.Application.Common.Exceptions;
using Agenda.Application.Ports;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Agenda.Infrastructure.Persistence;

/// <summary>
/// Commits the EF Core change tracker and then hands the domain events the
/// aggregates raised to the <see cref="IEventPublisher"/> port. Publishing
/// happens after the commit, so a broker outage can never roll back data that
/// was already accepted; it is logged and swallowed instead.
/// </summary>
internal sealed class UnitOfWork(
    AgendaDbContext dbContext,
    IEventPublisher eventPublisher,
    ILogger<UnitOfWork> logger) : IUnitOfWork
{
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var events = dbContext.CollectDomainEvents();

        int affected;

        try
        {
            affected = await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // BR-14: somebody else changed the row between read and write.
            throw new ConflictException(
                "BR-14",
                "This contact was changed by another request. Reload it and try again.");
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            // BR-04 / BR-05: the database caught a duplicate that slipped past
            // the application level check under concurrency.
            throw new ConflictException(
                "BR-04",
                "A contact with the same e-mail or phone number already exists in your agenda.");
        }

        if (events.Count > 0)
        {
            try
            {
                await eventPublisher.PublishAsync(events, cancellationToken);
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "{Count} domain event(s) could not be published; the transaction is already committed.",
                    events.Count);
            }
        }

        return affected;
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException?.Message.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase) == true;
}
