using Agenda.Application.Abstractions.Messaging;
using Agenda.Application.Contacts.Commands.Shared;
using Agenda.Application.Ports;
using MediatR;

namespace Agenda.Application.Contacts.Commands.DeleteContact;

internal sealed class DeleteContactCommandHandler(
    IContactRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock) : ICommandHandler<DeleteContactCommand, Unit>
{
    public async Task<Unit> Handle(DeleteContactCommand command, CancellationToken cancellationToken)
    {
        var contact = await OwnedContactLoader.LoadAsync(
            repository,
            command.Id,
            currentUser.Id,
            includeDeleted: false,
            cancellationToken);

        contact.Delete(clock.UtcNow);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
