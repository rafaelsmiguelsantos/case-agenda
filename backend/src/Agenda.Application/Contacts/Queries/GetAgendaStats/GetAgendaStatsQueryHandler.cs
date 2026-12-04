using Agenda.Application.Abstractions.Messaging;
using Agenda.Application.Contacts.Dtos;
using Agenda.Application.Ports;

namespace Agenda.Application.Contacts.Queries.GetAgendaStats;

internal sealed class GetAgendaStatsQueryHandler(
    IContactReadRepository readRepository,
    ICurrentUser currentUser) : IQueryHandler<GetAgendaStatsQuery, AgendaStatsDto>
{
    public Task<AgendaStatsDto> Handle(GetAgendaStatsQuery query, CancellationToken cancellationToken) =>
        readRepository.GetStatsAsync(currentUser.Id, cancellationToken);
}
