using Agenda.Domain.Contacts;
using Agenda.Domain.Contacts.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Agenda.Infrastructure.Persistence.Configurations;

internal sealed class ContactConfiguration : IEntityTypeConfiguration<Contact>
{
    public void Configure(EntityTypeBuilder<Contact> builder)
    {
        builder.ToTable("Contacts");

        builder.HasKey(contact => contact.Id);

        builder.Property(contact => contact.OwnerId)
            .IsRequired();

        // Value objects are stored as plain columns through converters: the
        // database stays simple while the domain keeps its invariants.
        builder.Property(contact => contact.Name)
            .HasColumnName("Name")
            .HasMaxLength(ContactName.MaxLength)
            .HasConversion(name => name.Value, value => ContactName.Create(value))
            .IsRequired();

        builder.Property(contact => contact.Email)
            .HasColumnName("Email")
            .HasMaxLength(EmailAddress.MaxLength)
            .HasConversion(email => email.Value, value => EmailAddress.Create(value))
            .IsRequired();

        // Only the canonical digits are persisted; the line type is derived when
        // the value object is rebuilt, so the two can never disagree.
        builder.Property(contact => contact.Phone)
            .HasColumnName("Phone")
            .HasMaxLength(11)
            .HasConversion(phone => phone.Digits, value => PhoneNumber.Create(value))
            .IsRequired();

        builder.Property(contact => contact.Category)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(contact => contact.BirthDate);

        builder.Property(contact => contact.Notes)
            .HasMaxLength(Contact.MaxNotesLength);

        builder.Property(contact => contact.IsFavorite)
            .IsRequired();

        builder.Property(contact => contact.CreatedAtUtc).IsRequired();
        builder.Property(contact => contact.UpdatedAtUtc).IsRequired();
        builder.Property(contact => contact.DeletedAtUtc);

        // BR-14: optimistic concurrency. A stale client update fails instead of
        // silently overwriting somebody else's change.
        builder.Property(contact => contact.Version)
            .IsConcurrencyToken()
            .IsRequired();

        builder.Ignore(contact => contact.IsDeleted);
        builder.Ignore(contact => contact.DomainEvents);

        // BR-04 / BR-05: uniqueness is enforced by the database as well, so two
        // concurrent requests cannot both pass the application level check.
        builder.HasIndex(contact => new { contact.OwnerId, contact.Email })
            .HasDatabaseName("UX_Contacts_Owner_Email")
            .HasFilter("\"DeletedAtUtc\" IS NULL")
            .IsUnique();

        builder.HasIndex(contact => new { contact.OwnerId, contact.Phone })
            .HasDatabaseName("UX_Contacts_Owner_Phone")
            .HasFilter("\"DeletedAtUtc\" IS NULL")
            .IsUnique();

        builder.HasIndex(contact => new { contact.OwnerId, contact.Name })
            .HasDatabaseName("IX_Contacts_Owner_Name");

        // BR-10: soft deleted rows are invisible unless a use case asks for them.
        builder.HasQueryFilter(contact => contact.DeletedAtUtc == null);
    }
}
