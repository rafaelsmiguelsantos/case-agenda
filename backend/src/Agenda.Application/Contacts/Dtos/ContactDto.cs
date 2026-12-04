namespace Agenda.Application.Contacts.Dtos;

/// <summary>Full representation of a contact as served by the API.</summary>
public sealed record ContactDto
{
    public Guid Id { get; init; }

    public string Name { get; init; } = string.Empty;

    /// <summary>Up to two letters, consumed by the avatar component in the frontend.</summary>
    public string Initials { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    /// <summary>Digits only, canonical storage format.</summary>
    public string Phone { get; init; } = string.Empty;

    /// <summary>Display format, e.g. <c>(11) 98765-4321</c>.</summary>
    public string PhoneFormatted { get; init; } = string.Empty;

    public string PhoneLineType { get; init; } = string.Empty;

    public int Category { get; init; }

    public string CategoryName { get; init; } = string.Empty;

    public DateOnly? BirthDate { get; init; }

    public int? Age { get; init; }

    public string? Notes { get; init; }

    public bool IsFavorite { get; init; }

    public DateTimeOffset CreatedAtUtc { get; init; }

    public DateTimeOffset UpdatedAtUtc { get; init; }
}
