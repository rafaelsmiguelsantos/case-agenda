using Agenda.Domain.Contacts;

namespace Agenda.Application.Contacts.Dtos;

public enum ContactSortField
{
    Name = 0,
    Email = 1,
    CreatedAt = 2,
    UpdatedAt = 3,
}

/// <summary>
/// Everything the list screen can ask for. Passed straight to the Dapper adapter,
/// which turns it into a parameterised SQL statement.
/// </summary>
public sealed record ContactQueryFilter
{
    public Guid OwnerId { get; init; }

    /// <summary>Free text matched against name, e-mail and phone digits.</summary>
    public string? Search { get; init; }

    public ContactCategory? Category { get; init; }

    public bool? OnlyFavorites { get; init; }

    /// <summary>When true the result contains only soft deleted rows (the recycle bin).</summary>
    public bool IncludeDeletedOnly { get; init; }

    public ContactSortField SortBy { get; init; } = ContactSortField.Name;

    public bool Descending { get; init; }

    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = AgendaPolicy.DefaultPageSize;
}
