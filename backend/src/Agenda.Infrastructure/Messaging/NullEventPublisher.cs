using Agenda.Application.Ports;
using Agenda.Domain.Common;
using Microsoft.Extensions.Logging;

namespace Agenda.Infrastructure.Messaging;

/// <summary>
/// Adapter used when messaging is disabled. It only traces what would have been
/// published, which keeps the application layer unaware of whether a broker
/// exists and lets the whole stack run with <c>docker compose</c> turned off.
/// </summary>
internal sealed class NullEventPublisher(ILogger<NullEventPublisher> logger) : IEventPublisher
{
    public Task PublishAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        logger.LogDebug(
            "Messaging disabled; {EventName} ({EventId}) was not published.",
            domainEvent.EventName,
            domainEvent.EventId);

        return Task.CompletedTask;
    }

    public Task PublishAsync(
        IEnumerable<IDomainEvent> domainEvents,
        CancellationToken cancellationToken = default)
    {
        foreach (var domainEvent in domainEvents)
        {
            logger.LogDebug(
                "Messaging disabled; {EventName} ({EventId}) was not published.",
                domainEvent.EventName,
                domainEvent.EventId);
        }

        return Task.CompletedTask;
    }
}
