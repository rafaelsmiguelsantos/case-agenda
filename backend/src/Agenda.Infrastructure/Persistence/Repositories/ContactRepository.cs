using Agenda.Application.Ports;
using Agenda.Domain.Contacts;
using Agenda.Domain.Contacts.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace Agenda.Infrastructure.Persistence.Repositories;

/// <summary>EF Core implementation of the write side port.</summary>
internal sealed class ContactRepository(AgendaDbContext dbContext) : IContactRepository
{
    public Task<Contact?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Contacts.FirstOrDefaultAsync(contact => contact.Id == id, cancellationToken);

    public Task<Contact?> GetByIdIncludingDeletedAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        dbContext.Contacts
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(contact => contact.Id == id, cancellationToken);

    public Task<bool> EmailExistsAsync(
        Guid ownerId,
        string email,
        Guid? exceptContactId = null,
        CancellationToken cancellationToken = default)
    {
        var value = EmailAddress.Create(email);

        return dbContext.Contacts
            .Where(contact => contact.OwnerId == ownerId && contact.Email == value)
            .Where(contact => exceptContactId == null || contact.Id != exceptContactId)
            .AnyAsync(cancellationToken);
    }

    public Task<bool> PhoneExistsAsync(
        Guid ownerId,
        string phoneDigits,
        Guid? exceptContactId = null,
        CancellationToken cancellationToken = default)
    {
        var value = PhoneNumber.Create(phoneDigits);

        return dbContext.Contacts
            .Where(contact => contact.OwnerId == ownerId && contact.Phone == value)
            .Where(contact => exceptContactId == null || contact.Id != exceptContactId)
            .AnyAsync(cancellationToken);
    }

    public Task<int> CountByOwnerAsync(Guid ownerId, CancellationToken cancellationToken = default) =>
        dbContext.Contacts.CountAsync(contact => contact.OwnerId == ownerId, cancellationToken);

    public Task<int> CountFavoritesByOwnerAsync(Guid ownerId, CancellationToken cancellationToken = default) =>
        dbContext.Contacts.CountAsync(
            contact => contact.OwnerId == ownerId && contact.IsFavorite,
            cancellationToken);

    public void Add(Contact contact) => dbContext.Contacts.Add(contact);
}
