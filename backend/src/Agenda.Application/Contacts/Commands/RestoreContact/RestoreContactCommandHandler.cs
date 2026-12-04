using Agenda.Application.Abstractions.Messaging;
using Agenda.Application.Common.Exceptions;
using Agenda.Application.Contacts.Commands.Shared;
using Agenda.Application.Contacts.Dtos;
using Agenda.Application.Ports;
using Agenda.Domain.Contacts;
using AutoMapper;

namespace Agenda.Application.Contacts.Commands.RestoreContact;

internal sealed class RestoreContactCommandHandler(
    IContactRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock,
    IMapper mapper) : ICommandHandler<RestoreContactCommand, ContactDto>
{
    public async Task<ContactDto> Handle(
        RestoreContactCommand command,
        CancellationToken cancellationToken)
    {
        var contact = await OwnedContactLoader.LoadAsync(
            repository,
            command.Id,
            currentUser.Id,
            includeDeleted: true,
            cancellationToken);

        // BR-12: restoring takes a slot back, so the quota is re-checked.
        var liveContacts = await repository.CountByOwnerAsync(currentUser.Id, cancellationToken);
        if (liveContacts >= AgendaPolicy.MaxContactsPerOwner)
        {
            throw new ConflictException(
                "BR-12",
                $"Restoring would exceed the maximum of {AgendaPolicy.MaxContactsPerOwner} contacts.");
        }

        // BR-04 and BR-05: while the contact was in the bin another one may have
        // taken its e-mail or phone.
        await ContactUniquenessGuard.EnsureAvailableAsync(
            repository,
            currentUser.Id,
            contact.Email,
            contact.Phone,
            exceptContactId: contact.Id,
            cancellationToken);

        contact.Restore(clock.UtcNow);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return mapper.Map<ContactDto>(contact);
    }
}
