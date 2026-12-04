using System.Text.RegularExpressions;
using Agenda.Domain.Common;

namespace Agenda.Domain.Contacts.ValueObjects;

/// <summary>
/// BR-02 — E-mail address.
/// Stored lower-cased and trimmed so uniqueness comparisons are deterministic;
/// at most 254 characters (RFC 5321 limit); single "@" with a dotted domain.
/// </summary>
public sealed partial class EmailAddress : ValueObject
{
    public const int MaxLength = 254;

    private EmailAddress(string value) => Value = value;

    public string Value { get; }

    public string Domain => Value.Split('@')[1];

    public static EmailAddress Create(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            throw new InvalidValueException("BR-02", "E-mail is required.");
        }

        var normalized = input.Trim().ToLowerInvariant();

        if (normalized.Length > MaxLength)
        {
            throw new InvalidValueException(
                "BR-02",
                $"E-mail must be at most {MaxLength} characters long.");
        }

        if (!Pattern().IsMatch(normalized))
        {
            throw new InvalidValueException("BR-02", $"'{input}' is not a valid e-mail address.");
        }

        return new EmailAddress(normalized);
    }

    public static bool TryCreate(string? input, out EmailAddress? email)
    {
        try
        {
            email = Create(input);
            return true;
        }
        catch (DomainException)
        {
            email = null;
            return false;
        }
    }

    protected override IEnumerable<object?> GetEqualityComponents() => [Value];

    public override string ToString() => Value;

    [GeneratedRegex(@"^[^@\s]+@[^@\s\.]+(\.[^@\s\.]+)+$", RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();
}
