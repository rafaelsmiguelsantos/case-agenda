using Agenda.Domain.Contacts;

namespace Agenda.Application.Ports;

/// <summary>
/// Write side port for the <see cref="Contact"/> aggregate. Returns aggregates,
/// never projections: anything read for display goes through
/// <see cref="IContactReadRepository"/>.
/// </summary>
public interface IContactRepository
{
    Task<Contact?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Includes soft deleted rows, needed by the restore use case.</summary>
    Task<Contact?> GetByIdIncludingDeletedAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>BR-04 — e-mail must be unique among an owner's live contacts.</summary>
    Task<bool> EmailExistsAsync(
        Guid ownerId,
        string email,
        Guid? exceptContactId = null,
        CancellationToken cancellationToken = default);

    /// <summary>BR-05 — phone must be unique among an owner's live contacts.</summary>
    Task<bool> PhoneExistsAsync(
        Guid ownerId,
        string phoneDigits,
        Guid? exceptContactId = null,
        CancellationToken cancellationToken = default);

    /// <summary>BR-12 — live contact count used to enforce the per owner quota.</summary>
    Task<int> CountByOwnerAsync(Guid ownerId, CancellationToken cancellationToken = default);

    /// <summary>BR-09 — favourite count used to enforce the per owner quota.</summary>
    Task<int> CountFavoritesByOwnerAsync(Guid ownerId, CancellationToken cancellationToken = default);

    void Add(Contact contact);
}
