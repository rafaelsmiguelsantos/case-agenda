using Agenda.Application.Abstractions.Messaging;
using Agenda.Application.Contacts.Commands.Shared;
using Agenda.Application.Contacts.Dtos;
using Agenda.Application.Ports;
using Agenda.Domain.Contacts.ValueObjects;
using AutoMapper;

namespace Agenda.Application.Contacts.Commands.UpdateContact;

internal sealed class UpdateContactCommandHandler(
    IContactRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock,
    IMapper mapper) : ICommandHandler<UpdateContactCommand, ContactDto>
{
    public async Task<ContactDto> Handle(
        UpdateContactCommand command,
        CancellationToken cancellationToken)
    {
        var contact = await OwnedContactLoader.LoadAsync(
            repository,
            command.Id,
            currentUser.Id,
            includeDeleted: false,
            cancellationToken);

        await ContactUniquenessGuard.EnsureAvailableAsync(
            repository,
            currentUser.Id,
            EmailAddress.Create(command.Email),
            PhoneNumber.Create(command.Phone),
            exceptContactId: contact.Id,
            cancellationToken);

        contact.Update(
            command.Name,
            command.Email,
            command.Phone,
            command.Category,
            command.BirthDate,
            command.Notes,
            clock.UtcNow);

        // BR-13: when nothing changed there is nothing to persist, but the
        // current state is still returned so the client stays in sync.
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return mapper.Map<ContactDto>(contact);
    }
}
