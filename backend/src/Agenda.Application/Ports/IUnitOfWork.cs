namespace Agenda.Application.Ports;

/// <summary>
/// Transactional boundary of a use case. Committing also dispatches the domain
/// events collected by the aggregates that took part in the transaction.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
