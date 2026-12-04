using Agenda.Application.Contacts.Dtos;
using Agenda.Application.Tests.Infrastructure;
using Agenda.Domain.Contacts;
using AutoMapper;

namespace Agenda.Application.Tests;

public sealed class MappingConfigurationTests
{
    private readonly FakeClock _clock = FakeClock.At(2026, 5, 10);

    [Fact]
    public void Every_declared_map_is_valid()
    {
        var mapper = TestMapper.Create(_clock);

        var act = () => mapper.ConfigurationProvider.AssertConfigurationIsValid();

        act.Should().NotThrow();
    }

    [Fact]
    public void Contact_is_projected_with_its_derived_fields()
    {
        var mapper = TestMapper.Create(_clock);

        var contact = Contact.Create(
            Guid.NewGuid(),
            "Ana Beatriz Moraes",
            "ANA@example.com",
            "+55 (11) 3030-4040",
            ContactCategory.Supplier,
            new DateOnly(1991, 4, 12),
            "  note  ",
            isFavorite: true,
            _clock.UtcNow);

        var dto = mapper.Map<ContactDto>(contact);

        dto.Name.Should().Be("Ana Beatriz Moraes");
        dto.Initials.Should().Be("AM");
        dto.Email.Should().Be("ana@example.com");
        dto.Phone.Should().Be("1130304040");
        dto.PhoneFormatted.Should().Be("(11) 3030-4040");
        dto.PhoneLineType.Should().Be("Landline");
        dto.Category.Should().Be((int)ContactCategory.Supplier);
        dto.CategoryName.Should().Be("Supplier");
        dto.Age.Should().Be(35);
        dto.Notes.Should().Be("note");
        dto.IsFavorite.Should().BeTrue();
    }
}
