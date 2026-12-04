using Agenda.Application.Abstractions.Messaging;
using Agenda.Application.Users.Dtos;

namespace Agenda.Application.Users.Commands.RegisterUser;

public sealed record RegisterUserCommand(
    string? DisplayName,
    string? Email,
    string? Password) : ICommand<AuthenticationDto>;
