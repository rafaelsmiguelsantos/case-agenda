using Agenda.Application.Abstractions.Messaging;
using Agenda.Application.Contacts.Dtos;

namespace Agenda.Application.Contacts.Queries.GetAgendaStats;

/// <summary>Read use case backing the dashboard cards.</summary>
public sealed record GetAgendaStatsQuery : IQuery<AgendaStatsDto>;
