using Agenda.Application.Contacts.Commands.CreateContact;
using Agenda.Application.Contacts.Dtos;
using Agenda.Application.Contacts.Queries.SearchContacts;
using Agenda.Domain.Contacts;
using FluentValidation.Results;

namespace Agenda.Application.Tests.Contacts;

public sealed class ContactValidatorTests
{
    private readonly CreateContactCommandValidator _validator = new();

    private static CreateContactCommand Command(
        string? name = "Ana Beatriz Moraes",
        string? email = "ana@example.com",
        string? phone = "11987654321",
        ContactCategory category = ContactCategory.Work,
        string? notes = null) =>
        new(name, email, phone, category, null, notes, false);

    [Fact]
    public void Accepts_a_well_formed_command() =>
        _validator.Validate(Command()).IsValid.Should().BeTrue();

    [Theory]
    [InlineData(null, "Name")]
    [InlineData("Jo", "Name")]
    public void Rejects_a_bad_name(string? name, string expectedProperty) =>
        PropertiesInError(_validator.Validate(Command(name: name))).Should().Contain(expectedProperty);

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("")]
    public void Rejects_a_bad_email(string email) =>
        PropertiesInError(_validator.Validate(Command(email: email))).Should().Contain("Email");

    [Theory]
    [InlineData("123")]
    [InlineData("11887654321")]
    public void Rejects_a_bad_phone(string phone) =>
        PropertiesInError(_validator.Validate(Command(phone: phone))).Should().Contain("Phone");

    [Fact]
    public void Rejects_an_unknown_category() =>
        PropertiesInError(_validator.Validate(Command(category: (ContactCategory)42)))
            .Should().Contain("Category");

    [Fact]
    public void Rejects_notes_over_the_limit() =>
        PropertiesInError(_validator.Validate(Command(notes: new string('x', 501))))
            .Should().Contain("Notes");

    [Theory]
    [InlineData(0, 10, "Page")]
    [InlineData(1, 0, "PageSize")]
    [InlineData(1, 101, "PageSize")]
    public void Search_rejects_out_of_range_paging(int page, int pageSize, string expectedProperty)
    {
        var result = new SearchContactsQueryValidator().Validate(
            new SearchContactsQuery(null, null, null, false, ContactSortField.Name, false, page, pageSize));

        PropertiesInError(result).Should().Contain(expectedProperty);
    }

    [Fact]
    public void Search_accepts_the_maximum_page_size() =>
        new SearchContactsQueryValidator()
            .Validate(new SearchContactsQuery(
                null, null, null, false, ContactSortField.Name, false, 1, AgendaPolicy.MaxPageSize))
            .IsValid.Should().BeTrue();

    private static IEnumerable<string> PropertiesInError(ValidationResult result) =>
        result.Errors.Select(error => error.PropertyName);
}
