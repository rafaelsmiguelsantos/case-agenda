using Agenda.Application.Abstractions.Messaging;
using Agenda.Application.Users.Dtos;

namespace Agenda.Application.Users.Commands.Login;

public sealed record LoginCommand(string? Email, string? Password) : ICommand<AuthenticationDto>;
