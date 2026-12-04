namespace Agenda.Api.IntegrationTests.Infrastructure;

/// <summary>
/// The shapes the SPA consumes, redeclared here on purpose: the tests assert on
/// the wire contract rather than on the server's own types, so a breaking rename
/// fails the suite.
/// </summary>
public sealed record ContactResponse
{
    public Guid Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Initials { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string Phone { get; init; } = string.Empty;

    public string PhoneFormatted { get; init; } = string.Empty;

    public string PhoneLineType { get; init; } = string.Empty;

    public int Category { get; init; }

    public string CategoryName { get; init; } = string.Empty;

    public DateOnly? BirthDate { get; init; }

    public int? Age { get; init; }

    public string? Notes { get; init; }

    public bool IsFavorite { get; init; }
}

public sealed record PagedResponse<T>
{
    public List<T> Items { get; init; } = [];

    public int Page { get; init; }

    public int PageSize { get; init; }

    public long TotalItems { get; init; }

    public int TotalPages { get; init; }
}

public sealed record StatsResponse
{
    public int TotalContacts { get; init; }

    public int Favorites { get; init; }

    public int Mobiles { get; init; }

    public int Landlines { get; init; }

    public int DeletedRecoverable { get; init; }

    public int RemainingQuota { get; init; }

    public List<CategoryCountResponse> ByCategory { get; init; } = [];
}

public sealed record CategoryCountResponse(int Category, string CategoryName, int Count);

/// <summary>RFC 7807 payload, including the business rule code extension.</summary>
public sealed record ProblemResponse
{
    public string? Title { get; init; }

    public int Status { get; init; }

    public string? Detail { get; init; }

    public string? Code { get; init; }

    public Dictionary<string, string[]>? Errors { get; init; }
}
