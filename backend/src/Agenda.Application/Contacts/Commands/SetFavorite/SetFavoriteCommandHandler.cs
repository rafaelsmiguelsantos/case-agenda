using Agenda.Application.Abstractions.Messaging;
using Agenda.Application.Contacts.Commands.Shared;
using Agenda.Application.Contacts.Dtos;
using Agenda.Application.Ports;
using AutoMapper;

namespace Agenda.Application.Contacts.Commands.SetFavorite;

internal sealed class SetFavoriteCommandHandler(
    IContactRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock,
    IMapper mapper) : ICommandHandler<SetFavoriteCommand, ContactDto>
{
    public async Task<ContactDto> Handle(SetFavoriteCommand command, CancellationToken cancellationToken)
    {
        var contact = await OwnedContactLoader.LoadAsync(
            repository,
            command.Id,
            currentUser.Id,
            includeDeleted: false,
            cancellationToken);

        if (command.IsFavorite && !contact.IsFavorite)
        {
            await FavoriteQuotaGuard.EnsureRoomAsync(repository, currentUser.Id, cancellationToken);
        }

        if (contact.ChangeFavorite(command.IsFavorite, clock.UtcNow))
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return mapper.Map<ContactDto>(contact);
    }
}
