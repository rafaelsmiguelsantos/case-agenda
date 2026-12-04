namespace Agenda.Application.Users.Dtos;

/// <summary>What the API hands back after a successful register or login.</summary>
public sealed record AuthenticationDto(
    Guid UserId,
    string DisplayName,
    string Email,
    string AccessToken,
    DateTimeOffset ExpiresAtUtc);
