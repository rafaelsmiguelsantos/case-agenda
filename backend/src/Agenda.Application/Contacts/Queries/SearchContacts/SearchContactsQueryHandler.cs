using Agenda.Application.Abstractions.Messaging;
using Agenda.Application.Common.Models;
using Agenda.Application.Contacts.Dtos;
using Agenda.Application.Ports;

namespace Agenda.Application.Contacts.Queries.SearchContacts;

internal sealed class SearchContactsQueryHandler(
    IContactReadRepository readRepository,
    ICurrentUser currentUser) : IQueryHandler<SearchContactsQuery, PagedResult<ContactDto>>
{
    public Task<PagedResult<ContactDto>> Handle(
        SearchContactsQuery query,
        CancellationToken cancellationToken)
    {
        var filter = new ContactQueryFilter
        {
            OwnerId = currentUser.Id,
            Search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(),
            Category = query.Category,
            OnlyFavorites = query.OnlyFavorites,
            IncludeDeletedOnly = query.DeletedOnly,
            SortBy = query.SortBy,
            Descending = query.Descending,
            Page = query.Page,
            PageSize = query.PageSize,
        };

        return readRepository.SearchAsync(filter, cancellationToken);
    }
}
