namespace Agenda.Domain.Contacts;

/// <summary>
/// Rules that span more than one contact and therefore cannot be enforced from
/// inside the <see cref="Contact"/> aggregate. The numbers live here so the use
/// cases, the tests and the documentation all read from a single source.
/// </summary>
public static class AgendaPolicy
{
    /// <summary>BR-12 — upper bound of live contacts a single owner may keep.</summary>
    public const int MaxContactsPerOwner = 1_000;

    /// <summary>BR-09 — upper bound of contacts an owner may flag as favourite.</summary>
    public const int MaxFavoritesPerOwner = 25;

    /// <summary>Largest page the read API will serve.</summary>
    public const int MaxPageSize = 100;

    public const int DefaultPageSize = 10;
}
