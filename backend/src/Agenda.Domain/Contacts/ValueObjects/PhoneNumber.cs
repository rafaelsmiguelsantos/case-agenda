using System.Text.RegularExpressions;
using Agenda.Domain.Common;

namespace Agenda.Domain.Contacts.ValueObjects;

/// <summary>
/// BR-03 — Brazilian phone number.
/// <para>
/// Input is accepted in any human format ("+55 (11) 98765-4321", "11987654321",
/// "11 3030-4040") and normalized to digits only. An optional 55 country prefix
/// is dropped. What is left must be 10 digits (landline) or 11 digits (mobile).
/// </para>
/// <list type="bullet">
///   <item>Area code (DDD) must be between 11 and 99.</item>
///   <item>11 digits: subscriber part must start with 9 (mobile).</item>
///   <item>10 digits: subscriber part must start with 2-5 (landline).</item>
/// </list>
/// </summary>
public sealed partial class PhoneNumber : ValueObject
{
    private PhoneNumber(string digits, PhoneLineType lineType)
    {
        Digits = digits;
        LineType = lineType;
    }

    /// <summary>Canonical storage format: 10 or 11 digits, no country code.</summary>
    public string Digits { get; }

    public PhoneLineType LineType { get; }

    public string AreaCode => Digits[..2];

    /// <summary>Display format: <c>(11) 98765-4321</c> or <c>(11) 3030-4040</c>.</summary>
    public string Formatted
    {
        get
        {
            var subscriber = Digits[2..];
            var split = subscriber.Length == 9 ? 5 : 4;
            return $"({AreaCode}) {subscriber[..split]}-{subscriber[split..]}";
        }
    }

    /// <summary>E.164 representation, used by messaging consumers.</summary>
    public string E164 => $"+55{Digits}";

    public static PhoneNumber Create(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            throw new InvalidValueException("BR-03", "Phone number is required.");
        }

        var digits = NonDigits().Replace(input, string.Empty);

        if (digits.Length is 12 or 13 && digits.StartsWith("55", StringComparison.Ordinal))
        {
            digits = digits[2..];
        }

        if (digits.Length is not (10 or 11))
        {
            throw new InvalidValueException(
                "BR-03",
                "Phone number must have 10 digits (landline) or 11 digits (mobile), "
                    + "optionally prefixed by the 55 country code.");
        }

        var areaCode = int.Parse(digits[..2]);
        if (areaCode is < 11 or > 99)
        {
            throw new InvalidValueException("BR-03", $"'{digits[..2]}' is not a valid Brazilian area code.");
        }

        var firstSubscriberDigit = digits[2];

        if (digits.Length == 11)
        {
            if (firstSubscriberDigit != '9')
            {
                throw new InvalidValueException(
                    "BR-03",
                    "An 11 digit Brazilian number is a mobile line and must start with 9 after the area code.");
            }

            return new PhoneNumber(digits, PhoneLineType.Mobile);
        }

        if (firstSubscriberDigit is < '2' or > '5')
        {
            throw new InvalidValueException(
                "BR-03",
                "A 10 digit Brazilian number is a landline and must start with a digit between 2 and 5 "
                    + "after the area code.");
        }

        return new PhoneNumber(digits, PhoneLineType.Landline);
    }

    public static bool TryCreate(string? input, out PhoneNumber? phone)
    {
        try
        {
            phone = Create(input);
            return true;
        }
        catch (DomainException)
        {
            phone = null;
            return false;
        }
    }

    protected override IEnumerable<object?> GetEqualityComponents() => [Digits];

    public override string ToString() => Formatted;

    [GeneratedRegex(@"\D")]
    private static partial Regex NonDigits();
}

public enum PhoneLineType
{
    Landline = 1,
    Mobile = 2,
}
