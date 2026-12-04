using Agenda.Application.Ports;
using Agenda.Domain.Contacts.ValueObjects;
using Agenda.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Agenda.Infrastructure.Persistence.Repositories;

internal sealed class UserRepository(AgendaDbContext dbContext) : IUserRepository
{
    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        if (!EmailAddress.TryCreate(email, out var value))
        {
            return Task.FromResult<User?>(null);
        }

        return dbContext.Users.FirstOrDefaultAsync(user => user.Email == value, cancellationToken);
    }

    public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default)
    {
        if (!EmailAddress.TryCreate(email, out var value))
        {
            return Task.FromResult(false);
        }

        return dbContext.Users.AnyAsync(user => user.Email == value, cancellationToken);
    }

    public void Add(User user) => dbContext.Users.Add(user);
}
