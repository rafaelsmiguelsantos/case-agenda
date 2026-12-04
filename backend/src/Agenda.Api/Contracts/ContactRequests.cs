using System.ComponentModel;
using Agenda.Application.Contacts.Commands.CreateContact;
using Agenda.Application.Contacts.Commands.UpdateContact;
using Agenda.Domain.Contacts;

namespace Agenda.Api.Contracts;

/// <summary>
/// Transport shapes. They are deliberately separate from the commands so the
/// public contract can evolve without touching the use cases, and so Swagger
/// documents exactly what the SPA sends.
/// </summary>
public sealed record CreateContactRequest
{
    /// <example>Ana Beatriz Moraes</example>
    public string? Name { get; init; }

    /// <example>ana.moraes@example.com</example>
    public string? Email { get; init; }

    /// <summary>Brazilian landline (10 digits) or mobile (11 digits); any mask is accepted.</summary>
    /// <example>(11) 98765-4321</example>
    public string? Phone { get; init; }

    [DefaultValue(ContactCategory.Personal)]
    public ContactCategory Category { get; init; } = ContactCategory.Personal;

    /// <example>1991-04-12</example>
    public DateOnly? BirthDate { get; init; }

    public string? Notes { get; init; }

    public bool IsFavorite { get; init; }

    public CreateContactCommand ToCommand() =>
        new(Name, Email, Phone, Category, BirthDate, Notes, IsFavorite);
}

public sealed record UpdateContactRequest
{
    public string? Name { get; init; }

    public string? Email { get; init; }

    public string? Phone { get; init; }

    [DefaultValue(ContactCategory.Personal)]
    public ContactCategory Category { get; init; } = ContactCategory.Personal;

    public DateOnly? BirthDate { get; init; }

    public string? Notes { get; init; }

    public UpdateContactCommand ToCommand(Guid id) =>
        new(id, Name, Email, Phone, Category, BirthDate, Notes);
}

public sealed record SetFavoriteRequest
{
    public bool IsFavorite { get; init; }
}
