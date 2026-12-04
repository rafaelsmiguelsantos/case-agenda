using Agenda.Application.Abstractions.Messaging;
using Agenda.Application.Ports;
using Agenda.Application.Users.Dtos;

namespace Agenda.Application.Users.Commands.Login;

internal sealed class LoginCommandHandler(
    IUserRepository users,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    IAccessTokenIssuer tokenIssuer,
    IClock clock) : ICommandHandler<LoginCommand, AuthenticationDto>
{
    public async Task<AuthenticationDto> Handle(LoginCommand command, CancellationToken cancellationToken)
    {
        var user = await users.GetByEmailAsync(
            command.Email?.Trim().ToLowerInvariant() ?? string.Empty,
            cancellationToken);

        // BR-17: the same opaque failure for an unknown e-mail and a wrong
        // password, so the endpoint cannot be used to enumerate accounts.
        if (user is null || !passwordHasher.Verify(command.Password!, user.PasswordHash))
        {
            throw new InvalidCredentialsException();
        }

        user.RegisterSuccessfulLogin(clock.UtcNow);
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
