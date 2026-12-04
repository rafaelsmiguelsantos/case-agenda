using Agenda.Domain.Common;
using Agenda.Domain.Contacts.ValueObjects;

namespace Agenda.Domain.Tests.Contacts;

/// <summary>BR-03.</summary>
public sealed class PhoneNumberTests
{
    [Theory]
    [InlineData("11987654321", "11987654321")]
    [InlineData("(11) 98765-4321", "11987654321")]
    [InlineData("+55 11 98765 4321", "11987654321")]
    [InlineData("5511987654321", "11987654321")]
    [InlineData("55 11 3030-4040", "1130304040")]
    public void Create_normalizes_any_mask_to_digits(string input, string expected) =>
        PhoneNumber.Create(input).Digits.Should().Be(expected);

    [Theory]
    [InlineData("11987654321", PhoneLineType.Mobile)]
    [InlineData("1130304040", PhoneLineType.Landline)]
    public void Create_derives_the_line_type(string input, PhoneLineType expected) =>
        PhoneNumber.Create(input).LineType.Should().Be(expected);

    [Theory]
    [InlineData("11987654321", "(11) 98765-4321")]
    [InlineData("1130304040", "(11) 3030-4040")]
    public void Formatted_applies_the_brazilian_mask(string input, string expected) =>
        PhoneNumber.Create(input).Formatted.Should().Be(expected);

    [Fact]
    public void E164_prefixes_the_country_code() =>
        PhoneNumber.Create("11987654321").E164.Should().Be("+5511987654321");

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("123")]
    [InlineData("119876543")]        // 9 digits
    [InlineData("119876543210")]     // 12 digits without a country code
    public void Create_rejects_a_wrong_number_of_digits(string? input)
    {
        var act = () => PhoneNumber.Create(input);

        act.Should().Throw<InvalidValueException>().Which.Code.Should().Be("BR-03");
    }

    [Theory]
    [InlineData("09987654321")]
    [InlineData("10987654321")]
    public void Create_rejects_an_invalid_area_code(string input)
    {
        var act = () => PhoneNumber.Create(input);

        act.Should().Throw<InvalidValueException>().WithMessage("*area code*");
    }

    [Fact]
    public void Create_rejects_an_eleven_digit_number_that_is_not_a_mobile()
    {
        var act = () => PhoneNumber.Create("11887654321");

        act.Should().Throw<InvalidValueException>().WithMessage("*must start with 9*");
    }

    [Theory]
    [InlineData("1190304040")]  // starts with 9 but only 10 digits
    [InlineData("1160304040")]
    public void Create_rejects_a_ten_digit_number_that_is_not_a_landline(string input)
    {
        var act = () => PhoneNumber.Create(input);

        act.Should().Throw<InvalidValueException>().WithMessage("*between 2 and 5*");
    }

    [Fact]
    public void Equality_ignores_the_input_mask() =>
        PhoneNumber.Create("(11) 98765-4321").Should().Be(PhoneNumber.Create("11987654321"));
}
