using Agenda.Domain.Common;

namespace Agenda.Domain.Contacts.Events;

public sealed record ContactCreatedDomainEvent(
    Guid ContactId,
    Guid OwnerId,
    string Name,
    string Email,
    string Phone) : DomainEvent
{
    public override string EventName => "agenda.contact.created";
}

public sealed record ContactUpdatedDomainEvent(
    Guid ContactId,
    Guid OwnerId,
    string Name,
    string Email,
    string Phone,
    IReadOnlyCollection<string> ChangedFields) : DomainEvent
{
    public override string EventName => "agenda.contact.updated";
}

public sealed record ContactDeletedDomainEvent(
    Guid ContactId,
    Guid OwnerId,
    string Email) : DomainEvent
{
    public override string EventName => "agenda.contact.deleted";
}

public sealed record ContactRestoredDomainEvent(
    Guid ContactId,
    Guid OwnerId) : DomainEvent
{
    public override string EventName => "agenda.contact.restored";
}

public sealed record ContactFavoriteChangedDomainEvent(
    Guid ContactId,
    Guid OwnerId,
    bool IsFavorite) : DomainEvent
{
    public override string EventName => "agenda.contact.favorite-changed";
}
