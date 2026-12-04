using Agenda.Application.Abstractions.Messaging;
using Agenda.Application.Common.Exceptions;
using Agenda.Application.Contacts.Dtos;
using Agenda.Application.Ports;

namespace Agenda.Application.Contacts.Queries.GetContactById;

internal sealed class GetContactByIdQueryHandler(
    IContactReadRepository readRepository,
    ICurrentUser currentUser) : IQueryHandler<GetContactByIdQuery, ContactDto>
{
    public async Task<ContactDto> Handle(GetContactByIdQuery query, CancellationToken cancellationToken)
    {
        // The owner id is part of the SQL predicate, so BR-11 is enforced by the
        // query itself and a foreign contact simply does not exist for this caller.
        var contact = await readRepository.GetByIdAsync(
            currentUser.Id,
            query.Id,
            query.IncludeDeleted,
            cancellationToken);

        return contact ?? throw new NotFoundException("Contact", query.Id);
    }
}
