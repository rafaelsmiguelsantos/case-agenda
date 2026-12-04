using Agenda.Domain.Common;

namespace Agenda.Application.Ports;

/// <summary>
/// Port for broadcasting domain events outside the process. The RabbitMQ adapter
/// implements it; a no-op adapter is used when messaging is disabled so the
/// application never has to know whether a broker exists.
/// </summary>
public interface IEventPublisher
{
    Task PublishAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default);

    Task PublishAsync(
        IEnumerable<IDomainEvent> domainEvents,
        CancellationToken cancellationToken = default);
}
