using System.Text;
using Agenda.Application.Common.Models;
using Agenda.Application.Contacts.Dtos;
using Agenda.Application.Ports;
using Agenda.Domain.Contacts;
using Dapper;

namespace Agenda.Infrastructure.Persistence.ReadModel;

/// <summary>
/// Dapper adapter for the read side. Queries are written by hand so the list
/// screen costs exactly one round trip for the page and one for the count, with
/// no change tracking and no aggregate materialisation.
/// <para>
/// Every statement filters by <c>OwnerId</c>, which is where BR-11 is enforced
/// for reads, and all user input travels as a parameter.
/// </para>
/// </summary>
internal sealed class DapperContactReadRepository(IDbConnectionFactory connectionFactory, IClock clock)
    : IContactReadRepository
{
    private const string Columns = """
        c."Id"            AS Id,
        c."Name"          AS Name,
        c."Email"         AS Email,
        c."Phone"         AS Phone,
        c."Category"      AS Category,
        c."BirthDate"     AS BirthDate,
        c."Notes"         AS Notes,
        c."IsFavorite"    AS IsFavorite,
        c."CreatedAtUtc"  AS CreatedAtUtc,
        c."UpdatedAtUtc"  AS UpdatedAtUtc
        """;

    public async Task<PagedResult<ContactDto>> SearchAsync(
        ContactQueryFilter filter,
        CancellationToken cancellationToken = default)
    {
        var pageSize = Math.Clamp(filter.PageSize, 1, AgendaPolicy.MaxPageSize);
        var page = Math.Max(filter.Page, 1);

        var parameters = new DynamicParameters();
        parameters.Add("OwnerId", filter.OwnerId.ToString());
        parameters.Add("Limit", pageSize);
        parameters.Add("Offset", (page - 1) * pageSize);

        var where = new StringBuilder(""" WHERE c."OwnerId" = @OwnerId COLLATE NOCASE """);

        where.Append(filter.IncludeDeletedOnly
            ? """ AND c."DeletedAtUtc" IS NOT NULL """
            : """ AND c."DeletedAtUtc" IS NULL """);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            // Phone is stored as digits only, so the search term is reduced to
            // digits before it is compared against that column.
            parameters.Add("Search", $"%{filter.Search.Trim().ToLowerInvariant()}%");
            parameters.Add("SearchDigits", $"%{new string(filter.Search.Where(char.IsDigit).ToArray())}%");

            where.Append("""
                 AND (lower(c."Name") LIKE @Search
                      OR lower(c."Email") LIKE @Search
                      OR (length(@SearchDigits) > 2 AND c."Phone" LIKE @SearchDigits))
                """);
        }

        if (filter.Category is not null)
        {
            parameters.Add("Category", (int)filter.Category.Value);
            where.Append(""" AND c."Category" = @Category """);
        }

        if (filter.OnlyFavorites == true)
        {
            where.Append(""" AND c."IsFavorite" = 1 """);
        }

        var orderBy = filter.SortBy switch
        {
            ContactSortField.Email => @"lower(c.""Email"")",
            ContactSortField.CreatedAt => @"c.""CreatedAtUtc""",
            ContactSortField.UpdatedAt => @"c.""UpdatedAtUtc""",
            _ => @"lower(c.""Name"")",
        };

        var direction = filter.Descending ? "DESC" : "ASC";

        var sql = $"""
            SELECT {Columns}
            FROM "Contacts" c
            {where}
            ORDER BY c."IsFavorite" DESC, {orderBy} {direction}
            LIMIT @Limit OFFSET @Offset;

            SELECT COUNT(1) FROM "Contacts" c {where};
            """;

        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        using var multi = await connection.QueryMultipleAsync(
            new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));

        var rows = (await multi.ReadAsync<ContactRow>()).ToArray();
        var total = await multi.ReadSingleAsync<long>();

        var today = clock.Today;
        var items = rows.Select(row => row.ToDto(today)).ToArray();

        return new PagedResult<ContactDto>(items, page, pageSize, total);
    }

    public async Task<ContactDto?> GetByIdAsync(
        Guid ownerId,
        Guid contactId,
        bool includeDeleted = false,
        CancellationToken cancellationToken = default)
    {
        var sql = $"""
            SELECT {Columns}
            FROM "Contacts" c
            WHERE c."OwnerId" = @OwnerId COLLATE NOCASE
              AND c."Id" = @Id COLLATE NOCASE
              {(includeDeleted ? string.Empty : @"AND c.""DeletedAtUtc"" IS NULL")}
            LIMIT 1;
            """;

        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        var row = await connection.QuerySingleOrDefaultAsync<ContactRow>(
            new CommandDefinition(
                sql,
                new { OwnerId = ownerId.ToString(), Id = contactId.ToString() },
                cancellationToken: cancellationToken));

        return row?.ToDto(clock.Today);
    }

    public async Task<AgendaStatsDto> GetStatsAsync(
        Guid ownerId,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                COUNT(1)                                                         AS TotalContacts,
                COALESCE(SUM(CASE WHEN "IsFavorite" = 1 THEN 1 ELSE 0 END), 0)   AS Favorites,
                COALESCE(SUM(CASE WHEN length("Phone") = 11 THEN 1 ELSE 0 END), 0) AS Mobiles,
                COALESCE(SUM(CASE WHEN length("Phone") = 10 THEN 1 ELSE 0 END), 0) AS Landlines,
                COALESCE(SUM(CASE WHEN "BirthDate" IS NOT NULL
                                   AND substr("BirthDate", 6, 2) = @Month
                              THEN 1 ELSE 0 END), 0)                             AS BirthdaysThisMonth
            FROM "Contacts"
            WHERE "OwnerId" = @OwnerId COLLATE NOCASE AND "DeletedAtUtc" IS NULL;

            SELECT COUNT(1)
            FROM "Contacts"
            WHERE "OwnerId" = @OwnerId COLLATE NOCASE AND "DeletedAtUtc" IS NOT NULL;

            SELECT "Category" AS Category, COUNT(1) AS Count
            FROM "Contacts"
            WHERE "OwnerId" = @OwnerId COLLATE NOCASE AND "DeletedAtUtc" IS NULL
            GROUP BY "Category"
            ORDER BY Count DESC;
            """;

        await using var connection = await connectionFactory.OpenAsync(cancellationToken);

        using var multi = await connection.QueryMultipleAsync(
            new CommandDefinition(
                sql,
                new
                {
                    OwnerId = ownerId.ToString(),
                    Month = clock.Today.Month.ToString("00"),
                },
                cancellationToken: cancellationToken));

        var totals = await multi.ReadSingleAsync<StatsRow>();
        var deleted = await multi.ReadSingleAsync<long>();
        var categories = (await multi.ReadAsync<CategoryRow>()).ToArray();

        return new AgendaStatsDto
        {
            TotalContacts = (int)totals.TotalContacts,
            Favorites = (int)totals.Favorites,
            Mobiles = (int)totals.Mobiles,
            Landlines = (int)totals.Landlines,
            BirthdaysThisMonth = (int)totals.BirthdaysThisMonth,
            DeletedRecoverable = (int)deleted,
            RemainingQuota = (int)Math.Max(AgendaPolicy.MaxContactsPerOwner - totals.TotalContacts, 0),
            ByCategory = categories
                .Select(row => new CategoryCountDto(
                    (int)row.Category,
                    Enum.IsDefined((ContactCategory)(int)row.Category)
                        ? ((ContactCategory)(int)row.Category).ToString()
                        : "Unknown",
                    (int)row.Count))
                .ToArray(),
        };
    }

    /// <summary>
    /// SQLite returns aggregates as 64 bit integers, so the row is read as
    /// <see cref="long"/> and narrowed once, here.
    /// </summary>
    private sealed record StatsRow(
        long TotalContacts,
        long Favorites,
        long Mobiles,
        long Landlines,
        long BirthdaysThisMonth);

    private sealed record CategoryRow(long Category, long Count);
}
