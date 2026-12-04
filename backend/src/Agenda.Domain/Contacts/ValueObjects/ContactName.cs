using System.Globalization;
using System.Text.RegularExpressions;
using Agenda.Domain.Common;

namespace Agenda.Domain.Contacts.ValueObjects;

/// <summary>
/// BR-01 — Contact name.
/// Trimmed, inner whitespace collapsed, 3 to 120 characters, letters (accents
/// included) plus space, apostrophe, hyphen and dot. Must contain at least one
/// letter so "..." or "---" is rejected.
/// </summary>
public sealed partial class ContactName : ValueObject
{
    public const int MinLength = 3;
    public const int MaxLength = 120;

    private ContactName(string value) => Value = value;

    public string Value { get; }

    /// <summary>First word of the name, handy for avatars and greetings.</summary>
    public string FirstName => Value.Split(' ')[0];

    /// <summary>Up to two letters used by the frontend avatar component.</summary>
    public string Initials
    {
        get
        {
            var words = Value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var first = words[0][..1];
            var last = words.Length > 1 ? words[^1][..1] : string.Empty;
            return (first + last).ToUpper(CultureInfo.InvariantCulture);
        }
    }

    public static ContactName Create(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            throw new InvalidValueException("BR-01", "Name is required.");
        }

        var normalized = WhitespaceRun().Replace(input.Trim(), " ");

        if (normalized.Length < MinLength)
        {
            throw new InvalidValueException(
                "BR-01",
                $"Name must be at least {MinLength} characters long.");
        }

        if (normalized.Length > MaxLength)
        {
            throw new InvalidValueException(
                "BR-01",
                $"Name must be at most {MaxLength} characters long.");
        }

        if (!AllowedCharacters().IsMatch(normalized))
        {
            throw new InvalidValueException(
                "BR-01",
                "Name may only contain letters, spaces, apostrophes, hyphens and dots.");
        }

        if (!normalized.Any(char.IsLetter))
        {
            throw new InvalidValueException("BR-01", "Name must contain at least one letter.");
        }

        return new ContactName(normalized);
    }

    protected override IEnumerable<object?> GetEqualityComponents() => [Value];

    public override string ToString() => Value;

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRun();

    [GeneratedRegex(@"^[\p{L}\p{M}\s'\-\.]+$")]
    private static partial Regex AllowedCharacters();
}
