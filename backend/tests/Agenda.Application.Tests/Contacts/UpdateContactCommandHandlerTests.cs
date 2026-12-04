using Agenda.Application.Common.Exceptions;
using Agenda.Application.Contacts.Commands.UpdateContact;
using Agenda.Application.Ports;
using Agenda.Application.Tests.Infrastructure;
using Agenda.Domain.Contacts;
using NSubstitute;

namespace Agenda.Application.Tests.Contacts;

public sealed class UpdateContactCommandHandlerTests
{
    private static readonly Guid Owner = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private readonly IContactRepository _repository = Substitute.For<IContactRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly FakeClock _clock = FakeClock.At(2026, 5, 10);

    private UpdateContactCommandHandler Handler() =>
        new(_repository, _unitOfWork, new FakeCurrentUser(Owner), _clock, TestMapper.Create(_clock));

    private Contact Existing(Guid? owner = null) => Contact.Create(
        owner ?? Owner,
        "Ana Beatriz Moraes",
        "ana@example.com",
        "11987654321",
        ContactCategory.Work,
        null,
        null,
        isFavorite: false,
        _clock.UtcNow);

    [Fact]
    public async Task Applies_the_new_values()
    {
        var contact = Existing();
        _repository.GetByIdAsync(contact.Id, Arg.Any<CancellationToken>()).Returns(contact);
        _clock.Advance(TimeSpan.FromHours(2));

        var dto = await Handler().Handle(
            new UpdateContactCommand(
                contact.Id,
                "Ana B. Moraes",
                "ana.moraes@example.com",
                "11912345678",
                ContactCategory.Family,
                new DateOnly(1991, 4, 12),
                "updated"),
            CancellationToken.None);

        dto.Name.Should().Be("Ana B. Moraes");
        dto.Email.Should().Be("ana.moraes@example.com");
        dto.CategoryName.Should().Be("Family");
        contact.Version.Should().Be(1);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Reports_a_missing_contact_as_not_found()
    {
        var id = Guid.NewGuid();
        _repository.GetByIdAsync(id, Arg.Any<CancellationToken>()).Returns((Contact?)null);

        var act = () => Handler().Handle(
            new UpdateContactCommand(id, "Ana Moraes", "a@example.com", "11987654321",
                ContactCategory.Work, null, null),
            CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Hides_a_contact_owned_by_somebody_else_behind_not_found()
    {
        var foreign = Existing(owner: Guid.NewGuid());
        _repository.GetByIdAsync(foreign.Id, Arg.Any<CancellationToken>()).Returns(foreign);

        var act = () => Handler().Handle(
            new UpdateContactCommand(foreign.Id, "Ana Moraes", "a@example.com", "11987654321",
                ContactCategory.Work, null, null),
            CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Excludes_the_contact_itself_from_the_uniqueness_check()
    {
        var contact = Existing();
        _repository.GetByIdAsync(contact.Id, Arg.Any<CancellationToken>()).Returns(contact);

        await Handler().Handle(
            new UpdateContactCommand(contact.Id, "Ana Beatriz Moraes", "ana@example.com",
                "11987654321", ContactCategory.Work, null, null),
            CancellationToken.None);

        await _repository.Received(1).EmailExistsAsync(
            Owner, "ana@example.com", contact.Id, Arg.Any<CancellationToken>());
        await _repository.Received(1).PhoneExistsAsync(
            Owner, "11987654321", contact.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Rejects_an_email_already_used_by_another_contact()
    {
        var contact = Existing();
        _repository.GetByIdAsync(contact.Id, Arg.Any<CancellationToken>()).Returns(contact);
        _repository
            .EmailExistsAsync(Owner, "taken@example.com", contact.Id, Arg.Any<CancellationToken>())
            .Returns(true);

        var act = () => Handler().Handle(
            new UpdateContactCommand(contact.Id, "Ana Moraes", "taken@example.com", "11987654321",
                ContactCategory.Work, null, null),
            CancellationToken.None);

        (await act.Should().ThrowAsync<ConflictException>()).Which.Code.Should().Be("BR-04");
    }
}
