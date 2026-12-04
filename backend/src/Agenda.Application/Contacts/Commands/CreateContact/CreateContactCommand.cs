using Agenda.Application.Abstractions.Messaging;
using Agenda.Application.Contacts.Dtos;
using Agenda.Domain.Contacts;

namespace Agenda.Application.Contacts.Commands.CreateContact;

/// <summary>Use case: add a new entry to the authenticated user's agenda.</summary>
public sealed record CreateContactCommand(
    string? Name,
    string? Email,
    string? Phone,
    ContactCategory Category,
    DateOnly? BirthDate,
    string? Notes,
    bool IsFavorite) : ICommand<ContactDto>;
