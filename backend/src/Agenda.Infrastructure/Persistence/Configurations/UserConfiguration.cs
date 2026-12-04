using Agenda.Domain.Contacts.ValueObjects;
using Agenda.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Agenda.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");

        builder.HasKey(user => user.Id);

        builder.Property(user => user.DisplayName)
            .HasMaxLength(80)
            .IsRequired();

        builder.Property(user => user.Email)
            .HasColumnName("Email")
            .HasMaxLength(EmailAddress.MaxLength)
            .HasConversion(email => email.Value, value => EmailAddress.Create(value))
            .IsRequired();

        builder.Property(user => user.PasswordHash)
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(user => user.CreatedAtUtc).IsRequired();
        builder.Property(user => user.LastLoginAtUtc);

        builder.Ignore(user => user.DomainEvents);

        // BR-16: one account per e-mail address.
        builder.HasIndex(user => user.Email)
            .HasDatabaseName("UX_Users_Email")
            .IsUnique();
    }
}
