using Agenda.Application.Abstractions.Messaging;
using Agenda.Application.Contacts.Dtos;

namespace Agenda.Application.Contacts.Commands.SetFavorite;

/// <summary>Use case: flag or unflag a contact as favourite (BR-09).</summary>
public sealed record SetFavoriteCommand(Guid Id, bool IsFavorite) : ICommand<ContactDto>;
