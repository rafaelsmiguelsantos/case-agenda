using Agenda.Application.Common.Exceptions;
using Agenda.Application.Ports;
using Agenda.Domain.Contacts;

namespace Agenda.Application.Contacts.Commands.Shared;

/// <summary>BR-09 — favourites are capped per owner.</summary>
internal static class FavoriteQuotaGuard
{
    public static async Task EnsureRoomAsync(
        IContactRepository repository,
        Guid ownerId,
        CancellationToken cancellationToken)
    {
        var favorites = await repository.CountFavoritesByOwnerAsync(ownerId, cancellationToken);

        if (favorites >= AgendaPolicy.MaxFavoritesPerOwner)
        {
            throw new ConflictException(
                "BR-09",
                $"You can keep at most {AgendaPolicy.MaxFavoritesPerOwner} favourite contacts.");
        }
    }
}
