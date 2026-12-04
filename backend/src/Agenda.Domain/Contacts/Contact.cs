using Agenda.Domain.Common;
using Agenda.Domain.Contacts.Events;
using Agenda.Domain.Contacts.ValueObjects;

namespace Agenda.Domain.Contacts;

/// <summary>
/// Aggregate root of the agenda: a single entry owned by one user.
/// <para>
/// Every state transition goes through a method on this class, so the invariants
/// below can never be bypassed by an adapter. Rules that need to look at other
/// rows (uniqueness, quotas) are checked by the use case before it calls these
/// methods and are backed by database constraints — see <c>docs/business-rules.md</c>.
/// </para>
/// </summary>
public sealed class Contact : AggregateRoot
{
    /// <summary>BR-08 — free text notes limit.</summary>
    public const int MaxNotesLength = 500;

    /// <summary>BR-07 — nobody in the agenda is older than this.</summary>
    public const int MaxAgeInYears = 120;

    /// <summary>BR-10 — a soft deleted contact can only be restored inside this window.</summary>
    public static readonly TimeSpan RestoreWindow = TimeSpan.FromDays(30);

    // EF Core materialization constructor.
    private Contact()
    {
        Name = null!;
        Email = null!;
        Phone = null!;
    }

    private Contact(
        Guid id,
        Guid ownerId,
        ContactName name,
        EmailAddress email,
        PhoneNumber phone,
        ContactCategory category,
        DateOnly? birthDate,
        string? notes,
        bool isFavorite,
        DateTimeOffset nowUtc)
    {
        Id = id;
        OwnerId = ownerId;
        Name = name;
        Email = email;
        Phone = phone;
        Category = category;
        BirthDate = birthDate;
        Notes = notes;
        IsFavorite = isFavorite;
        CreatedAtUtc = nowUtc;
        UpdatedAtUtc = nowUtc;
    }

    public Guid OwnerId { get; private set; }

    public ContactName Name { get; private set; }

    public EmailAddress Email { get; private set; }

    public PhoneNumber Phone { get; private set; }

    public ContactCategory Category { get; private set; }

    public DateOnly? BirthDate { get; private set; }

    public string? Notes { get; private set; }

    public bool IsFavorite { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public DateTimeOffset? DeletedAtUtc { get; private set; }

    public bool IsDeleted => DeletedAtUtc is not null;

    /// <summary>Row version used for optimistic concurrency (BR-14).</summary>
    public int Version { get; private set; }

    public static Contact Create(
        Guid ownerId,
        string? name,
        string? email,
        string? phone,
        ContactCategory category,
        DateOnly? birthDate,
        string? notes,
        bool isFavorite,
        DateTimeOffset nowUtc)
    {
        if (ownerId == Guid.Empty)
        {
            throw new BusinessRuleViolationException("BR-11", "A contact must belong to an owner.");
        }

        var contactName = ContactName.Create(name);
        var contactEmail = EmailAddress.Create(email);
        var contactPhone = PhoneNumber.Create(phone);

        EnsureCategoryIsKnown(category);
        var normalizedNotes = NormalizeNotes(notes);
        EnsureBirthDateIsPlausible(birthDate, nowUtc);

        var contact = new Contact(
            Guid.NewGuid(),
            ownerId,
            contactName,
            contactEmail,
            contactPhone,
            category,
            birthDate,
            normalizedNotes,
            isFavorite,
            nowUtc);

        contact.Raise(new ContactCreatedDomainEvent(
            contact.Id,
            ownerId,
            contactName.Value,
            contactEmail.Value,
            contactPhone.Digits));

        return contact;
    }

    /// <summary>
    /// Applies a full update. Returns the list of fields that actually changed;
    /// an update that changes nothing is a no-op (BR-13): no version bump, no event.
    /// </summary>
    public IReadOnlyCollection<string> Update(
        string? name,
        string? email,
        string? phone,
        ContactCategory category,
        DateOnly? birthDate,
        string? notes,
        DateTimeOffset nowUtc)
    {
        EnsureNotDeleted();

        var newName = ContactName.Create(name);
        var newEmail = EmailAddress.Create(email);
        var newPhone = PhoneNumber.Create(phone);

        EnsureCategoryIsKnown(category);
        var newNotes = NormalizeNotes(notes);
        EnsureBirthDateIsPlausible(birthDate, nowUtc);

        var changed = new List<string>(6);

        if (Name != newName)
        {
            Name = newName;
            changed.Add(nameof(Name));
        }

        if (Email != newEmail)
        {
            Email = newEmail;
            changed.Add(nameof(Email));
        }

        if (Phone != newPhone)
        {
            Phone = newPhone;
            changed.Add(nameof(Phone));
        }

        if (Category != category)
        {
            Category = category;
            changed.Add(nameof(Category));
        }

        if (BirthDate != birthDate)
        {
            BirthDate = birthDate;
            changed.Add(nameof(BirthDate));
        }

        if (Notes != newNotes)
        {
            Notes = newNotes;
            changed.Add(nameof(Notes));
        }

        if (changed.Count == 0)
        {
            return changed;
        }

        Touch(nowUtc);

        Raise(new ContactUpdatedDomainEvent(
            Id,
            OwnerId,
            Name.Value,
            Email.Value,
            Phone.Digits,
            changed));

        return changed;
    }

    /// <summary>BR-09 — the favourite quota is checked by the use case before this call.</summary>
    public bool ChangeFavorite(bool isFavorite, DateTimeOffset nowUtc)
    {
        EnsureNotDeleted();

        if (IsFavorite == isFavorite)
        {
            return false;
        }

        IsFavorite = isFavorite;
        Touch(nowUtc);
        Raise(new ContactFavoriteChangedDomainEvent(Id, OwnerId, isFavorite));
        return true;
    }

    /// <summary>BR-10 — deletion is logical, so an accidental removal can be undone.</summary>
    public void Delete(DateTimeOffset nowUtc)
    {
        if (IsDeleted)
        {
            throw new BusinessRuleViolationException(
                "BR-10",
                "This contact has already been deleted.");
        }

        DeletedAtUtc = nowUtc;
        IsFavorite = false;
        Touch(nowUtc);
        Raise(new ContactDeletedDomainEvent(Id, OwnerId, Email.Value));
    }

    /// <summary>BR-10 — restore is only possible inside <see cref="RestoreWindow"/>.</summary>
    public void Restore(DateTimeOffset nowUtc)
    {
        if (!IsDeleted)
        {
            throw new BusinessRuleViolationException("BR-10", "This contact is not deleted.");
        }

        if (nowUtc - DeletedAtUtc!.Value > RestoreWindow)
        {
            throw new BusinessRuleViolationException(
                "BR-10",
                $"A contact can only be restored within {RestoreWindow.TotalDays:0} days of its deletion.");
        }

        DeletedAtUtc = null;
        Touch(nowUtc);
        Raise(new ContactRestoredDomainEvent(Id, OwnerId));
    }

    /// <summary>BR-11 — ownership check used by every use case that loads a contact.</summary>
    public bool IsOwnedBy(Guid userId) => OwnerId == userId;

    /// <summary>Age in completed years, or null when no birth date is known.</summary>
    public int? AgeOn(DateOnly today)
    {
        if (BirthDate is null)
        {
            return null;
        }

        var age = today.Year - BirthDate.Value.Year;
        if (BirthDate.Value > today.AddYears(-age))
        {
            age--;
        }

        return age;
    }

    private void Touch(DateTimeOffset nowUtc)
    {
        UpdatedAtUtc = nowUtc;
        Version++;
    }

    private void EnsureNotDeleted()
    {
        if (IsDeleted)
        {
            throw new BusinessRuleViolationException(
                "BR-10",
                "A deleted contact cannot be changed. Restore it first.");
        }
    }

    private static void EnsureCategoryIsKnown(ContactCategory category)
    {
        if (!Enum.IsDefined(category))
        {
            throw new InvalidValueException("BR-06", $"'{(int)category}' is not a known contact category.");
        }
    }

    private static string? NormalizeNotes(string? notes)
    {
        if (string.IsNullOrWhiteSpace(notes))
        {
            return null;
        }

        var trimmed = notes.Trim();

        if (trimmed.Length > MaxNotesLength)
        {
            throw new InvalidValueException(
                "BR-08",
                $"Notes must be at most {MaxNotesLength} characters long.");
        }

        return trimmed;
    }

    private static void EnsureBirthDateIsPlausible(DateOnly? birthDate, DateTimeOffset nowUtc)
    {
        if (birthDate is null)
        {
            return;
        }

        var today = DateOnly.FromDateTime(nowUtc.UtcDateTime);

        if (birthDate > today)
        {
            throw new InvalidValueException("BR-07", "Birth date cannot be in the future.");
        }

        if (birthDate < today.AddYears(-MaxAgeInYears))
        {
            throw new InvalidValueException(
                "BR-07",
                $"Birth date cannot be more than {MaxAgeInYears} years ago.");
        }
    }
}
