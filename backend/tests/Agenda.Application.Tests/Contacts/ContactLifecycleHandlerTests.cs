using Agenda.Application.Common.Exceptions;
using Agenda.Application.Contacts.Commands.DeleteContact;
using Agenda.Application.Contacts.Commands.RestoreContact;
using Agenda.Application.Contacts.Commands.SetFavorite;
using Agenda.Application.Ports;
using Agenda.Application.Tests.Infrastructure;
using Agenda.Domain.Contacts;
using NSubstitute;

namespace Agenda.Application.Tests.Contacts;

/// <summary>Delete, restore and favourite use cases: BR-09, BR-10, BR-11, BR-12.</summary>
public sealed class ContactLifecycleHandlerTests
{
    private static readonly Guid Owner = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private readonly IContactRepository _repository = Substitute.For<IContactRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly FakeClock _clock = FakeClock.At(2026, 5, 10);

    private Contact AContact(bool isFavorite = false) => Contact.Create(
        Owner,
        "Ana Beatriz Moraes",
        "ana@example.com",
        "11987654321",
        ContactCategory.Work,
        null,
        null,
        isFavorite,
        _clock.UtcNow);

    [Fact]
    public async Task Delete_soft_deletes_and_saves()
    {
        var contact = AContact();
        _repository.GetByIdAsync(contact.Id, Arg.Any<CancellationToken>()).Returns(contact);

        var handler = new DeleteContactCommandHandler(
            _repository, _unitOfWork, new FakeCurrentUser(Owner), _clock);

        await handler.Handle(new DeleteContactCommand(contact.Id), CancellationToken.None);

        contact.IsDeleted.Should().BeTrue();
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Restore_brings_a_deleted_contact_back()
    {
        var contact = AContact();
        contact.Delete(_clock.UtcNow);
        _repository
            .GetByIdIncludingDeletedAsync(contact.Id, Arg.Any<CancellationToken>())
            .Returns(contact);
        _clock.Advance(TimeSpan.FromDays(3));

        var handler = new RestoreContactCommandHandler(
            _repository, _unitOfWork, new FakeCurrentUser(Owner), _clock, TestMapper.Create(_clock));

        var dto = await handler.Handle(new RestoreContactCommand(contact.Id), CancellationToken.None);

        dto.Id.Should().Be(contact.Id);
        contact.IsDeleted.Should().BeFalse();
    }

    [Fact]
    public async Task Restore_is_refused_when_the_email_was_taken_meanwhile()
    {
        var contact = AContact();
        contact.Delete(_clock.UtcNow);
        _repository
            .GetByIdIncludingDeletedAsync(contact.Id, Arg.Any<CancellationToken>())
            .Returns(contact);
        _repository
            .EmailExistsAsync(Owner, "ana@example.com", contact.Id, Arg.Any<CancellationToken>())
            .Returns(true);

        var handler = new RestoreContactCommandHandler(
            _repository, _unitOfWork, new FakeCurrentUser(Owner), _clock, TestMapper.Create(_clock));

        var act = () => handler.Handle(new RestoreContactCommand(contact.Id), CancellationToken.None);

        (await act.Should().ThrowAsync<ConflictException>()).Which.Code.Should().Be("BR-04");
        contact.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task Restore_is_refused_when_the_quota_is_full()
    {
        var contact = AContact();
        contact.Delete(_clock.UtcNow);
        _repository
            .GetByIdIncludingDeletedAsync(contact.Id, Arg.Any<CancellationToken>())
            .Returns(contact);
        _repository
            .CountByOwnerAsync(Owner, Arg.Any<CancellationToken>())
            .Returns(AgendaPolicy.MaxContactsPerOwner);

        var handler = new RestoreContactCommandHandler(
            _repository, _unitOfWork, new FakeCurrentUser(Owner), _clock, TestMapper.Create(_clock));

        var act = () => handler.Handle(new RestoreContactCommand(contact.Id), CancellationToken.None);

        (await act.Should().ThrowAsync<ConflictException>()).Which.Code.Should().Be("BR-12");
    }

    [Fact]
    public async Task SetFavorite_checks_the_quota_before_flagging()
    {
        var contact = AContact();
        _repository.GetByIdAsync(contact.Id, Arg.Any<CancellationToken>()).Returns(contact);
        _repository
            .CountFavoritesByOwnerAsync(Owner, Arg.Any<CancellationToken>())
            .Returns(AgendaPolicy.MaxFavoritesPerOwner);

        var handler = new SetFavoriteCommandHandler(
            _repository, _unitOfWork, new FakeCurrentUser(Owner), _clock, TestMapper.Create(_clock));

        var act = () => handler.Handle(new SetFavoriteCommand(contact.Id, true), CancellationToken.None);

        (await act.Should().ThrowAsync<ConflictException>()).Which.Code.Should().Be("BR-09");
        contact.IsFavorite.Should().BeFalse();
    }

    [Fact]
    public async Task SetFavorite_does_not_touch_the_database_when_nothing_changes()
    {
        var contact = AContact(isFavorite: true);
        _repository.GetByIdAsync(contact.Id, Arg.Any<CancellationToken>()).Returns(contact);

        var handler = new SetFavoriteCommandHandler(
            _repository, _unitOfWork, new FakeCurrentUser(Owner), _clock, TestMapper.Create(_clock));

        var dto = await handler.Handle(new SetFavoriteCommand(contact.Id, true), CancellationToken.None);

        dto.IsFavorite.Should().BeTrue();
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SetFavorite_skips_the_quota_check_when_unflagging()
    {
        var contact = AContact(isFavorite: true);
        _repository.GetByIdAsync(contact.Id, Arg.Any<CancellationToken>()).Returns(contact);

        var handler = new SetFavoriteCommandHandler(
            _repository, _unitOfWork, new FakeCurrentUser(Owner), _clock, TestMapper.Create(_clock));

        var dto = await handler.Handle(new SetFavoriteCommand(contact.Id, false), CancellationToken.None);

        dto.IsFavorite.Should().BeFalse();
        await _repository.DidNotReceive()
            .CountFavoritesByOwnerAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }
}
