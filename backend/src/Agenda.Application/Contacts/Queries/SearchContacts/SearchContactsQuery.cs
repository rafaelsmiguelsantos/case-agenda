using Agenda.Application.Abstractions.Messaging;
using Agenda.Application.Common.Models;
using Agenda.Application.Contacts.Dtos;
using Agenda.Domain.Contacts;

namespace Agenda.Application.Contacts.Queries.SearchContacts;

/// <summary>Read use case backing the agenda list screen.</summary>
public sealed record SearchContactsQuery(
    string? Search,
    ContactCategory? Category,
    bool? OnlyFavorites,
    bool DeletedOnly,
    ContactSortField SortBy,
    bool Descending,
    int Page,
    int PageSize) : IQuery<PagedResult<ContactDto>>;
