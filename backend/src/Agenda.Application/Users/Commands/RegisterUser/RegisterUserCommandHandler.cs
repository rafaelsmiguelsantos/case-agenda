using Agenda.Application.Abstractions.Messaging;
using Agenda.Application.Common.Exceptions;
using Agenda.Application.Ports;
using Agenda.Application.Users.Dtos;
using Agenda.Domain.Contacts.ValueObjects;
using Agenda.Domain.Users;

namespace Agenda.Application.Users.Commands.RegisterUser;

internal sealed class RegisterUserCommandHandler(
    IUserRepository users,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    IAccessTokenIssuer tokenIssuer,
    IClock clock) : ICommandHandler<RegisterUserCommand, AuthenticationDto>
{
    public async Task<AuthenticationDto> Handle(
        RegisterUserCommand command,
        CancellationToken cancellationToken)
    {
        var email = EmailAddress.Create(command.Email);

        // BR-16: one account per e-mail address.
        if (await users.EmailExistsAsync(email.Value, cancellationToken))
        {
            throw new ConflictException("BR-16", "This e-mail address is already registered.");
        }

        var user = User.Register(
            command.DisplayName,
            command.Email,
            command.Password,
            passwordHasher.Hash,
            clock.UtcNow);

        users.Add(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var token = tokenIssuer.Issue(user);

        return new AuthenticationDto(
            user.Id,
            user.DisplayName,
            user.Email.Value,
            token.Value,
            token.ExpiresAtUtc);
    }
}
