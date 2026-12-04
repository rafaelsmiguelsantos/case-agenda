using Agenda.Application.Abstractions.Messaging;
using Agenda.Application.Contacts.Dtos;

namespace Agenda.Application.Contacts.Queries.GetContactById;

public sealed record GetContactByIdQuery(Guid Id, bool IncludeDeleted = false) : IQuery<ContactDto>;
