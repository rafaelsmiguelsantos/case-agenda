using Agenda.Application.Abstractions.Messaging;
using MediatR;

namespace Agenda.Application.Contacts.Commands.DeleteContact;

/// <summary>Use case: soft delete a contact (BR-10).</summary>
public sealed record DeleteContactCommand(Guid Id) : ICommand<Unit>;
