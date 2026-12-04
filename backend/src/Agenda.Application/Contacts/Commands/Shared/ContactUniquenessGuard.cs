using Agenda.Application.Common.Exceptions;
using Agenda.Application.Ports;
using Agenda.Domain.Contacts.ValueObjects;

namespace Agenda.Application.Contacts.Commands.Shared;

/// <summary>
/// BR-04 and BR-05 cannot be checked inside the aggregate because they span the
/// whole agenda of an owner. They are verified here, shared by create and update,
/// and backed by unique indexes in the database for the concurrent case.
/// </summary>
internal static class ContactUniquenessGuard
{
    public static async Task EnsureAvailableAsync(
        IContactRepository repository,
        Guid ownerId,
        EmailAddress email,
        PhoneNumber phone,
        Guid? exceptContactId,
        CancellationToken cancellationToken)
    {
        if (await repository.EmailExistsAsync(ownerId, email.Value, exceptContactId, cancellationToken))
        {
            throw new ConflictException(
                "BR-04",
                $"You already have a contact using the e-mail '{email.Value}'.");
        }

        if (await repository.PhoneExistsAsync(ownerId, phone.Digits, exceptContactId, cancellationToken))
        {
            throw new ConflictException(
                "BR-05",
                $"You already have a contact using the phone number '{phone.Formatted}'.");
        }
    }
}
