using Agenda.Application.Common.Models;
using Agenda.Application.Contacts.Dtos;

namespace Agenda.Application.Ports;

/// <summary>
/// Read side port. Implemented with Dapper over hand written SQL: queries are
/// shaped for the screen that consumes them and never materialise aggregates.
/// </summary>
public interface IContactReadRepository
{
    Task<PagedResult<ContactDto>> SearchAsync(
        ContactQueryFilter filter,
        CancellationToken cancellationToken = default);

    Task<ContactDto?> GetByIdAsync(
        Guid ownerId,
        Guid contactId,
        bool includeDeleted = false,
        CancellationToken cancellationToken = default);

    Task<AgendaStatsDto> GetStatsAsync(Guid ownerId, CancellationToken cancellationToken = default);
}
