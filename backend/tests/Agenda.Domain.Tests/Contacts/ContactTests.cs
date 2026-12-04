using Agenda.Domain.Common;
using Agenda.Domain.Contacts;
using Agenda.Domain.Contacts.Events;

namespace Agenda.Domain.Tests.Contacts;

/// <summary>Aggregate level rules: BR-06 to BR-11 and BR-13.</summary>
public sealed class ContactTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 10, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid Owner = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static Contact AContact(
        string name = "Ana Beatriz Moraes",
        string email = "ana@example.com",
        string phone = "11987654321",
        ContactCategory category = ContactCategory.Work,
        DateOnly? birthDate = null,
        string? notes = null,
        bool isFavorite = false,
        Guid? owner = null) =>
        Contact.Create(
            owner ?? Owner,
            name,
            email,
            phone,
            category,
            birthDate,
            notes,
            isFavorite,
            Now);

    [Fact]
    public void Create_builds_a_normalized_contact()
    {
        var contact = AContact(name: " ana  moraes ", email: "ANA@Example.com", phone: "+55 (11) 98765-4321");

        contact.Id.Should().NotBeEmpty();
        contact.OwnerId.Should().Be(Owner);
        contact.Name.Value.Should().Be("ana moraes");
        contact.Email.Value.Should().Be("ana@example.com");
        contact.Phone.Digits.Should().Be("11987654321");
        contact.CreatedAtUtc.Should().Be(Now);
        contact.UpdatedAtUtc.Should().Be(Now);
        contact.IsDeleted.Should().BeFalse();
        contact.Version.Should().Be(0);
    }

    [Fact]
    public void Create_raises_a_creation_event()
    {
        var contact = AContact();

        contact.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<ContactCreatedDomainEvent>()
            .Which.EventName.Should().Be("agenda.contact.created");
    }

    [Fact]
    public void Create_requires_an_owner()
    {
        var act = () => AContact(owner: Guid.Empty);

        act.Should().Throw<BusinessRuleViolationException>().Which.Code.Should().Be("BR-11");
    }

    [Fact]
    public void Create_rejects_an_unknown_category()
    {
        var act = () => AContact(category: (ContactCategory)777);

        act.Should().Throw<InvalidValueException>().Which.Code.Should().Be("BR-06");
    }

    [Fact]
    public void Create_rejects_notes_over_the_limit()
    {
        var act = () => AContact(notes: new string('x', Contact.MaxNotesLength + 1));

        act.Should().Throw<InvalidValueException>().Which.Code.Should().Be("BR-08");
    }

    [Fact]
    public void Create_trims_notes_and_treats_blank_as_absent()
    {
        AContact(notes: "  hello  ").Notes.Should().Be("hello");
        AContact(notes: "   ").Notes.Should().BeNull();
    }

    [Fact]
    public void Create_rejects_a_birth_date_in_the_future()
    {
        var act = () => AContact(birthDate: DateOnly.FromDateTime(Now.UtcDateTime).AddDays(1));

        act.Should().Throw<InvalidValueException>().Which.Code.Should().Be("BR-07");
    }

    [Fact]
    public void Create_rejects_an_implausibly_old_birth_date()
    {
        var act = () => AContact(birthDate: new DateOnly(1800, 1, 1));

        act.Should().Throw<InvalidValueException>().WithMessage("*120 years*");
    }

    [Fact]
    public void Create_accepts_today_as_a_birth_date() =>
        AContact(birthDate: DateOnly.FromDateTime(Now.UtcDateTime)).AgeOn(DateOnly.FromDateTime(Now.UtcDateTime))
            .Should().Be(0);

    [Theory]
    [InlineData("1991-04-12", 35)]
    [InlineData("1991-05-10", 35)]
    [InlineData("1991-05-11", 34)]
    public void AgeOn_counts_completed_years(string birthDate, int expected) =>
        AContact(birthDate: DateOnly.Parse(birthDate))
            .AgeOn(new DateOnly(2026, 5, 10))
            .Should().Be(expected);

    [Fact]
    public void AgeOn_is_null_without_a_birth_date() =>
        AContact().AgeOn(new DateOnly(2026, 5, 10)).Should().BeNull();

    [Fact]
    public void Update_reports_the_fields_that_changed_and_raises_one_event()
    {
        var contact = AContact();
        contact.ClearDomainEvents();

        var changed = contact.Update(
            "Ana B. Moraes",
            "ana.moraes@example.com",
            "11987654321",
            ContactCategory.Family,
            new DateOnly(1991, 4, 12),
            "new note",
            Now.AddMinutes(5));

        changed.Should().BeEquivalentTo(["Name", "Email", "Category", "BirthDate", "Notes"]);
        contact.Version.Should().Be(1);
        contact.UpdatedAtUtc.Should().Be(Now.AddMinutes(5));

        contact.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<ContactUpdatedDomainEvent>()
            .Which.ChangedFields.Should().NotContain("Phone");
    }

    [Fact]
    public void Update_with_identical_values_is_a_no_op()
    {
        var contact = AContact(notes: "same");
        contact.ClearDomainEvents();

        var changed = contact.Update(
            "Ana Beatriz Moraes",
            "ana@example.com",
            "(11) 98765-4321",
            ContactCategory.Work,
            null,
            " same ",
            Now.AddHours(1));

        changed.Should().BeEmpty();
        contact.Version.Should().Be(0);
        contact.UpdatedAtUtc.Should().Be(Now);
        contact.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void Delete_marks_the_contact_and_drops_the_favourite_flag()
    {
        var contact = AContact(isFavorite: true);

        contact.Delete(Now.AddDays(1));

        contact.IsDeleted.Should().BeTrue();
        contact.DeletedAtUtc.Should().Be(Now.AddDays(1));
        contact.IsFavorite.Should().BeFalse();
        contact.DomainEvents.Should().ContainItemsAssignableTo<ContactDeletedDomainEvent>();
    }

    [Fact]
    public void Delete_twice_is_rejected()
    {
        var contact = AContact();
        contact.Delete(Now);

        var act = () => contact.Delete(Now);

        act.Should().Throw<BusinessRuleViolationException>().Which.Code.Should().Be("BR-10");
    }

    [Fact]
    public void A_deleted_contact_cannot_be_updated()
    {
        var contact = AContact();
        contact.Delete(Now);

        var act = () => contact.Update(
            "Other Name", "other@example.com", "11987654321", ContactCategory.Other, null, null, Now);

        act.Should().Throw<BusinessRuleViolationException>().WithMessage("*Restore it first*");
    }

    [Fact]
    public void A_deleted_contact_cannot_be_favourited()
    {
        var contact = AContact();
        contact.Delete(Now);

        var act = () => contact.ChangeFavorite(true, Now);

        act.Should().Throw<BusinessRuleViolationException>().Which.Code.Should().Be("BR-10");
    }

    [Fact]
    public void Restore_brings_the_contact_back_inside_the_window()
    {
        var contact = AContact();
        contact.Delete(Now);
        contact.ClearDomainEvents();

        contact.Restore(Now.AddDays(29));

        contact.IsDeleted.Should().BeFalse();
        contact.DeletedAtUtc.Should().BeNull();
        contact.DomainEvents.Should().ContainItemsAssignableTo<ContactRestoredDomainEvent>();
    }

    [Fact]
    public void Restore_is_refused_after_the_window()
    {
        var contact = AContact();
        contact.Delete(Now);

        var act = () => contact.Restore(Now.Add(Contact.RestoreWindow).AddSeconds(1));

        act.Should().Throw<BusinessRuleViolationException>().WithMessage("*within 30 days*");
    }

    [Fact]
    public void Restore_of_a_live_contact_is_refused()
    {
        var act = () => AContact().Restore(Now);

        act.Should().Throw<BusinessRuleViolationException>().WithMessage("*not deleted*");
    }

    [Fact]
    public void ChangeFavorite_reports_whether_anything_changed()
    {
        var contact = AContact();

        contact.ChangeFavorite(true, Now.AddMinutes(1)).Should().BeTrue();
        contact.IsFavorite.Should().BeTrue();

        contact.ChangeFavorite(true, Now.AddMinutes(2)).Should().BeFalse();
        contact.Version.Should().Be(1);
    }

    [Fact]
    public void IsOwnedBy_only_accepts_the_owner()
    {
        var contact = AContact();

        contact.IsOwnedBy(Owner).Should().BeTrue();
        contact.IsOwnedBy(Guid.NewGuid()).Should().BeFalse();
    }
}
