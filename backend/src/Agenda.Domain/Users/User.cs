using Agenda.Domain.Common;
using Agenda.Domain.Contacts.ValueObjects;

namespace Agenda.Domain.Users;

/// <summary>
/// The agenda owner. Authentication is part of this case study only to the extent
/// needed to prove ownership of contacts (BR-11), so the aggregate stays small:
/// an identity, a display name and a salted password hash produced by an adapter.
/// </summary>
public sealed class User : AggregateRoot
{
    public const int MinPasswordLength = 8;
    public const int MaxPasswordLength = 128;

    private User()
    {
        DisplayName = null!;
        Email = null!;
        PasswordHash = null!;
    }

    private User(Guid id, string displayName, EmailAddress email, string passwordHash, DateTimeOffset nowUtc)
    {
        Id = id;
        DisplayName = displayName;
        Email = email;
        PasswordHash = passwordHash;
        CreatedAtUtc = nowUtc;
    }

    public string DisplayName { get; private set; }

    public EmailAddress Email { get; private set; }

    public string PasswordHash { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset? LastLoginAtUtc { get; private set; }

    /// <summary>
    /// BR-15 — password strength is validated here, before the adapter hashes it,
    /// so the rule cannot be skipped by calling the hasher directly.
    /// </summary>
    public static User Register(
        string? displayName,
        string? email,
        string? plainPassword,
        Func<string, string> hasher,
        DateTimeOffset nowUtc)
    {
        if (string.IsNullOrWhiteSpace(displayName) || displayName.Trim().Length < 2)
        {
            throw new InvalidValueException("BR-15", "Display name must be at least 2 characters long.");
        }

        var userEmail = EmailAddress.Create(email);
        EnsurePasswordIsStrong(plainPassword);

        return new User(Guid.NewGuid(), displayName.Trim(), userEmail, hasher(plainPassword!), nowUtc);
    }

    public void RegisterSuccessfulLogin(DateTimeOffset nowUtc) => LastLoginAtUtc = nowUtc;

    public static void EnsurePasswordIsStrong(string? plainPassword)
    {
        if (string.IsNullOrWhiteSpace(plainPassword))
        {
            throw new InvalidValueException("BR-15", "Password is required.");
        }

        if (plainPassword.Length is < MinPasswordLength or > MaxPasswordLength)
        {
            throw new InvalidValueException(
                "BR-15",
                $"Password must be between {MinPasswordLength} and {MaxPasswordLength} characters long.");
        }

        if (!plainPassword.Any(char.IsLetter) || !plainPassword.Any(char.IsDigit))
        {
            throw new InvalidValueException(
                "BR-15",
                "Password must contain at least one letter and one digit.");
        }
    }
}
