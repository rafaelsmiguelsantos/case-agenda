using Agenda.Application.Common.Exceptions;
using Agenda.Application.Contacts.Commands.CreateContact;
using Agenda.Application.Ports;
using Agenda.Application.Tests.Infrastructure;
using Agenda.Domain.Contacts;
using NSubstitute;

namespace Agenda.Application.Tests.Contacts;

public sealed class CreateContactCommandHandlerTests
{
    private static readonly Guid Owner = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private readonly IContactRepository _repository = Substitute.For<IContactRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly FakeClock _clock = FakeClock.At(2026, 5, 10);

    private CreateContactCommandHandler Handler() =>
        new(_repository, _unitOfWork, new FakeCurrentUser(Owner), _clock, TestMapper.Create(_clock));

    private static CreateContactCommand AValidCommand(bool isFavorite = false) => new(
        "Ana Beatriz Moraes",
        "ana@example.com",
        "(11) 98765-4321",
        ContactCategory.Work,
        new DateOnly(1991, 4, 12),
        "Billing squad.",
        isFavorite);

    [Fact]
    public async Task Creates_the_contact_for_the_authenticated_owner()
    {
        var handler = Handler();

        var dto = await handler.Handle(AValidCommand(), CancellationToken.None);

        dto.Name.Should().Be("Ana Beatriz Moraes");
        dto.Phone.Should().Be("11987654321");

        _repository.Received(1).Add(Arg.Is<Contact>(c =>
            c.OwnerId == Owner && c.Email.Value == "ana@example.com"));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Rejects_a_duplicated_email_with_BR_04()
    {
        _repository
            .EmailExistsAsync(Owner, "ana@example.com", null, Arg.Any<CancellationToken>())
            .Returns(true);

        var act = () => Handler().Handle(AValidCommand(), CancellationToken.None);

        (await act.Should().ThrowAsync<ConflictException>()).Which.Code.Should().Be("BR-04");
        _repository.DidNotReceive().Add(Arg.Any<Contact>());
    }

    [Fact]
    public async Task Rejects_a_duplicated_phone_with_BR_05()
    {
        _repository
            .PhoneExistsAsync(Owner, "11987654321", null, Arg.Any<CancellationToken>())
            .Returns(true);

        var act = () => Handler().Handle(AValidCommand(), CancellationToken.None);

        (await act.Should().ThrowAsync<ConflictException>()).Which.Code.Should().Be("BR-05");
    }

    [Fact]
    public async Task Rejects_creation_past_the_contact_quota_with_BR_12()
    {
        _repository
            .CountByOwnerAsync(Owner, Arg.Any<CancellationToken>())
            .Returns(AgendaPolicy.MaxContactsPerOwner);

        var act = () => Handler().Handle(AValidCommand(), CancellationToken.None);

        (await act.Should().ThrowAsync<ConflictException>()).Which.Code.Should().Be("BR-12");
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Rejects_a_new_favourite_past_the_favourite_quota_with_BR_09()
    {
        _repository
            .CountFavoritesByOwnerAsync(Owner, Arg.Any<CancellationToken>())
            .Returns(AgendaPolicy.MaxFavoritesPerOwner);

        var act = () => Handler().Handle(AValidCommand(isFavorite: true), CancellationToken.None);

        (await act.Should().ThrowAsync<ConflictException>()).Which.Code.Should().Be("BR-09");
    }

    [Fact]
    public async Task Does_not_check_the_favourite_quota_for_a_plain_contact()
    {
        _repository
            .CountFavoritesByOwnerAsync(Owner, Arg.Any<CancellationToken>())
            .Returns(AgendaPolicy.MaxFavoritesPerOwner);

        await Handler().Handle(AValidCommand(isFavorite: false), CancellationToken.None);

        await _repository.DidNotReceive()
            .CountFavoritesByOwnerAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }
}
