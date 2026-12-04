using Agenda.Application.Common.Models;
using Agenda.Application.Contacts.Dtos;
using Agenda.Application.Contacts.Queries.GetContactById;
using Agenda.Application.Contacts.Queries.SearchContacts;
using Agenda.Application.Common.Exceptions;
using Agenda.Application.Ports;
using Agenda.Application.Tests.Infrastructure;
using Agenda.Domain.Contacts;
using NSubstitute;

namespace Agenda.Application.Tests.Contacts;

public sealed class SearchContactsQueryHandlerTests
{
    private static readonly Guid Owner = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private readonly IContactReadRepository _readRepository =
        Substitute.For<IContactReadRepository>();

    [Fact]
    public async Task Scopes_the_filter_to_the_authenticated_owner_and_trims_the_search_term()
    {
        _readRepository
            .SearchAsync(Arg.Any<ContactQueryFilter>(), Arg.Any<CancellationToken>())
            .Returns(PagedResult<ContactDto>.Empty(1, 10));

        var handler = new SearchContactsQueryHandler(_readRepository, new FakeCurrentUser(Owner));

        await handler.Handle(
            new SearchContactsQuery("  ana  ", ContactCategory.Work, true, false,
                ContactSortField.Email, true, 2, 25),
            CancellationToken.None);

        await _readRepository.Received(1).SearchAsync(
            Arg.Is<ContactQueryFilter>(f =>
                f.OwnerId == Owner
                && f.Search == "ana"
                && f.Category == ContactCategory.Work
                && f.OnlyFavorites == true
                && f.SortBy == ContactSortField.Email
                && f.Descending
                && f.Page == 2
                && f.PageSize == 25),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Turns_a_blank_search_term_into_no_filter()
    {
        _readRepository
            .SearchAsync(Arg.Any<ContactQueryFilter>(), Arg.Any<CancellationToken>())
            .Returns(PagedResult<ContactDto>.Empty(1, 10));

        var handler = new SearchContactsQueryHandler(_readRepository, new FakeCurrentUser(Owner));

        await handler.Handle(
            new SearchContactsQuery("   ", null, null, false, ContactSortField.Name, false, 1, 10),
            CancellationToken.None);

        await _readRepository.Received(1).SearchAsync(
            Arg.Is<ContactQueryFilter>(f => f.Search == null),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetById_reports_an_unknown_contact_as_not_found()
    {
        var id = Guid.NewGuid();
        _readRepository
            .GetByIdAsync(Owner, id, false, Arg.Any<CancellationToken>())
            .Returns((ContactDto?)null);

        var handler = new GetContactByIdQueryHandler(_readRepository, new FakeCurrentUser(Owner));

        var act = () => handler.Handle(new GetContactByIdQuery(id), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }
}
