using System.Globalization;
using Agenda.Application.Contacts.Dtos;
using Agenda.Domain.Contacts;
using Agenda.Domain.Contacts.ValueObjects;

namespace Agenda.Infrastructure.Persistence.ReadModel;

/// <summary>
/// Raw shape returned by the Dapper queries. SQLite stores GUIDs, dates and
/// booleans as TEXT/INTEGER, so the row is read with primitive types and then
/// projected through the domain value objects — that way the formatting rules
/// (initials, phone mask) have exactly one implementation.
/// </summary>
internal sealed class ContactRow
{
    public string Id { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string Phone { get; init; } = string.Empty;

    public int Category { get; init; }

    public string? BirthDate { get; init; }

    public string? Notes { get; init; }

    public long IsFavorite { get; init; }

    public string CreatedAtUtc { get; init; } = string.Empty;

    public string UpdatedAtUtc { get; init; } = string.Empty;

    public ContactDto ToDto(DateOnly today)
    {
        var name = ContactName.Create(Name);
        var phone = PhoneNumber.Create(Phone);
        var category = (ContactCategory)Category;
        var birthDate = ParseDateOnly(BirthDate);

        return new ContactDto
        {
            Id = Guid.Parse(Id),
            Name = name.Value,
            Initials = name.Initials,
            Email = Email,
            Phone = phone.Digits,
            PhoneFormatted = phone.Formatted,
            PhoneLineType = phone.LineType.ToString(),
            Category = Category,
            CategoryName = Enum.IsDefined(category) ? category.ToString() : "Unknown",
            BirthDate = birthDate,
            Age = CalculateAge(birthDate, today),
            Notes = Notes,
            IsFavorite = IsFavorite != 0,
            CreatedAtUtc = ParseTimestamp(CreatedAtUtc),
            UpdatedAtUtc = ParseTimestamp(UpdatedAtUtc),
        };
    }

    private static int? CalculateAge(DateOnly? birthDate, DateOnly today)
    {
        if (birthDate is null)
        {
            return null;
        }

        var age = today.Year - birthDate.Value.Year;
        if (birthDate.Value > today.AddYears(-age))
        {
            age--;
        }

        return age;
    }

    private static DateOnly? ParseDateOnly(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? null
            : DateOnly.FromDateTime(DateTime.Parse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None));

    private static DateTimeOffset ParseTimestamp(string value) =>
        DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
}
