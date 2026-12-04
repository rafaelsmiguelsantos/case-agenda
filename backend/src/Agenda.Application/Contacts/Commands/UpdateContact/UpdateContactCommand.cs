using Agenda.Application.Abstractions.Messaging;
using Agenda.Application.Contacts.Dtos;
using Agenda.Domain.Contacts;

namespace Agenda.Application.Contacts.Commands.UpdateContact;

/// <summary>Use case: replace the editable fields of an existing contact.</summary>
public sealed record UpdateContactCommand(
    Guid Id,
    string? Name,
    string? Email,
    string? Phone,
    ContactCategory Category,
    DateOnly? BirthDate,
    string? Notes) : ICommand<ContactDto>;
