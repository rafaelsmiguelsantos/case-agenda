using Agenda.Domain.Common;
using Agenda.Domain.Contacts.ValueObjects;

namespace Agenda.Domain.Tests.Contacts;

/// <summary>BR-02.</summary>
public sealed class EmailAddressTests
{
    [Theory]
    [InlineData(" Ana.Moraes@Example.COM ", "ana.moraes@example.com")]
    [InlineData("a+tag@sub.domain.co.uk", "a+tag@sub.domain.co.uk")]
    public void Create_normalizes_case_and_whitespace(string input, string expected) =>
        EmailAddress.Create(input).Value.Should().Be(expected);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("no-at-sign")]
    [InlineData("two@@example.com")]
    [InlineData("missing@domain")]
    [InlineData("spaces in@example.com")]
    [InlineData("@example.com")]
    [InlineData("trailing@example.")]
    public void Create_rejects_malformed_addresses(string? input)
    {
        var act = () => EmailAddress.Create(input);

        act.Should().Throw<InvalidValueException>().Which.Code.Should().Be("BR-02");
    }

    [Fact]
    public void Create_rejects_an_address_over_the_rfc_limit()
    {
        var act = () => EmailAddress.Create(new string('a', 250) + "@example.com");

        act.Should().Throw<InvalidValueException>().WithMessage("*at most 254*");
    }

    [Fact]
    public void Domain_exposes_the_part_after_the_at_sign() =>
        EmailAddress.Create("ana@example.com").Domain.Should().Be("example.com");

    [Fact]
    public void TryCreate_reports_failure_without_throwing()
    {
        EmailAddress.TryCreate("nope", out var email).Should().BeFalse();
        email.Should().BeNull();
    }

    [Fact]
    public void Equality_ignores_case() =>
        EmailAddress.Create("ANA@example.com").Should().Be(EmailAddress.Create("ana@example.com"));
}
