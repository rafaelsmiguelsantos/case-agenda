using Agenda.Domain.Users;

namespace Agenda.Application.Ports;

public sealed record AccessToken(string Value, DateTimeOffset ExpiresAtUtc);

/// <summary>Port for minting the bearer token returned by the login use case.</summary>
public interface IAccessTokenIssuer
{
    AccessToken Issue(User user);
}
