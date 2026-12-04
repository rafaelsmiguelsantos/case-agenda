using Agenda.Domain.Common;
using Agenda.Domain.Contacts.ValueObjects;

namespace Agenda.Domain.Tests.Contacts;

/// <summary>BR-01.</summary>
public sealed class ContactNameTests
{
    [Theory]
    [InlineData("  Ana   Beatriz  Moraes ", "Ana Beatriz Moraes")]
    [InlineData("Jean-Pierre O'Neill", "Jean-Pierre O'Neill")]
    [InlineData("José da Silva Jr.", "José da Silva Jr.")]
    public void Create_trims_and_collapses_whitespace(string input, string expected) =>
        ContactName.Create(input).Value.Should().Be(expected);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_rejects_a_missing_name(string? input)
    {
        var act = () => ContactName.Create(input);

        act.Should().Throw<InvalidValueException>().Which.Code.Should().Be("BR-01");
    }

    [Fact]
    public void Create_rejects_a_name_shorter_than_the_minimum()
    {
        var act = () => ContactName.Create("Jo");

        act.Should().Throw<InvalidValueException>()
            .WithMessage("*at least 3 characters*");
    }

    [Fact]
    public void Create_rejects_a_name_longer_than_the_maximum()
    {
        var act = () => ContactName.Create(new string('a', ContactName.MaxLength + 1));

        act.Should().Throw<InvalidValueException>().WithMessage("*at most 120 characters*");
    }

    [Theory]
    [InlineData("Ana 123")]
    [InlineData("Ana <script>")]
    [InlineData("robert@example.com")]
    public void Create_rejects_characters_that_are_not_part_of_a_name(string input)
    {
        var act = () => ContactName.Create(input);

        act.Should().Throw<InvalidValueException>().Which.Code.Should().Be("BR-01");
    }

    [Fact]
    public void Create_rejects_punctuation_only_input()
    {
        var act = () => ContactName.Create("...");

        act.Should().Throw<InvalidValueException>().WithMessage("*at least one letter*");
    }

    [Theory]
    [InlineData("Ana Beatriz Moraes", "AM")]
    [InlineData("Madonna Ciccone", "MC")]
    [InlineData("Ayrton", "A")]
    public void Initials_takes_the_first_and_last_word(string input, string expected) =>
        ContactName.Create(input).Initials.Should().Be(expected);

    [Fact]
    public void FirstName_is_the_first_word() =>
        ContactName.Create("Ana Beatriz Moraes").FirstName.Should().Be("Ana");

    [Fact]
    public void Equality_is_structural() =>
        ContactName.Create("Ana Moraes").Should().Be(ContactName.Create(" Ana  Moraes "));
}
