using Agenda.Application.Abstractions.Messaging;
using Agenda.Application.Common.Exceptions;
using Agenda.Application.Contacts.Commands.Shared;
using Agenda.Application.Contacts.Dtos;
using Agenda.Application.Ports;
using Agenda.Domain.Contacts;
using AutoMapper;

namespace Agenda.Application.Contacts.Commands.CreateContact;

internal sealed class CreateContactCommandHandler(
    IContactRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock,
    IMapper mapper) : ICommandHandler<CreateContactCommand, ContactDto>
{
    public async Task<ContactDto> Handle(
        CreateContactCommand command,
        CancellationToken cancellationToken)
    {
        var ownerId = currentUser.Id;

        // BR-12: quota of live contacts per owner.
        var liveContacts = await repository.CountByOwnerAsync(ownerId, cancellationToken);
        if (liveContacts >= AgendaPolicy.MaxContactsPerOwner)
        {
            throw new ConflictException(
                "BR-12",
                $"Your agenda already holds the maximum of {AgendaPolicy.MaxContactsPerOwner} contacts.");
        }

        // BR-09: favourite quota, checked before the aggregate is built so the
        // caller gets one clear error instead of a partially applied change.
        if (command.IsFavorite)
        {
            await FavoriteQuotaGuard.EnsureRoomAsync(repository, ownerId, cancellationToken);
        }

        var contact = Contact.Create(
            ownerId,
            command.Name,
            command.Email,
            command.Phone,
            command.Category,
            command.BirthDate,
            command.Notes,
            command.IsFavorite,
            clock.UtcNow);

        await ContactUniquenessGuard.EnsureAvailableAsync(
            repository,
            ownerId,
            contact.Email,
            contact.Phone,
            exceptContactId: null,
            cancellationToken);

        repository.Add(contact);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return mapper.Map<ContactDto>(contact);
    }
}
