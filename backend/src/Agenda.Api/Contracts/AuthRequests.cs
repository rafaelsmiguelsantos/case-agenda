using Agenda.Application.Users.Commands.Login;
using Agenda.Application.Users.Commands.RegisterUser;

namespace Agenda.Api.Contracts;

public sealed record RegisterRequest
{
    /// <example>Demo User</example>
    public string? DisplayName { get; init; }

    /// <example>demo@agenda.dev</example>
    public string? Email { get; init; }

    /// <summary>At least 8 characters, with one letter and one digit.</summary>
    /// <example>agenda123</example>
    public string? Password { get; init; }

    public RegisterUserCommand ToCommand() => new(DisplayName, Email, Password);
}

public sealed record LoginRequest
{
    /// <example>demo@agenda.dev</example>
    public string? Email { get; init; }

    /// <example>agenda123</example>
    public string? Password { get; init; }

    public LoginCommand ToCommand() => new(Email, Password);
}
