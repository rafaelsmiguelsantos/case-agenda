using Agenda.Application.Abstractions.Messaging;
using Agenda.Application.Contacts.Dtos;

namespace Agenda.Application.Contacts.Commands.RestoreContact;

/// <summary>Use case: bring a soft deleted contact back (BR-10).</summary>
public sealed record RestoreContactCommand(Guid Id) : ICommand<ContactDto>;
