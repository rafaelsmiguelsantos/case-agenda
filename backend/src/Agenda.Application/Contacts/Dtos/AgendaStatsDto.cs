namespace Agenda.Application.Contacts.Dtos;

/// <summary>Dashboard figures, read in a single Dapper round trip.</summary>
public sealed record AgendaStatsDto
{
    public int TotalContacts { get; init; }

    public int Favorites { get; init; }

    public int Mobiles { get; init; }

    public int Landlines { get; init; }

    public int BirthdaysThisMonth { get; init; }

    public int DeletedRecoverable { get; init; }

    public IReadOnlyList<CategoryCountDto> ByCategory { get; init; } = [];

    /// <summary>BR-12 — how much of the per owner quota is still free.</summary>
    public int RemainingQuota { get; init; }
}

public sealed record CategoryCountDto(int Category, string CategoryName, int Count);
