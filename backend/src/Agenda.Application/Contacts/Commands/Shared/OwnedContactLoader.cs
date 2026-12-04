using Agenda.Application.Common.Exceptions;
using Agenda.Application.Ports;
using Agenda.Domain.Contacts;

namespace Agenda.Application.Contacts.Commands.Shared;

/// <summary>
/// BR-11 — loads a contact and proves the caller owns it. A contact owned by
/// somebody else is reported as "not found" so ids cannot be probed.
/// </summary>
internal static class OwnedContactLoader
{
    public static async Task<Contact> LoadAsync(
        IContactRepository repository,
        Guid contactId,
        Guid ownerId,
        bool includeDeleted,
        CancellationToken cancellationToken)
    {
        var contact = includeDeleted
            ? await repository.GetByIdIncludingDeletedAsync(contactId, cancellationToken)
            : await repository.GetByIdAsync(contactId, cancellationToken);

        if (contact is null || !contact.IsOwnedBy(ownerId))
        {
            throw new NotFoundException("Contact", contactId);
        }

        return contact;
    }
}
