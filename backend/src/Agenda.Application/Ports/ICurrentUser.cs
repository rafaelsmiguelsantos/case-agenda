namespace Agenda.Application.Ports;

/// <summary>
/// Port exposing the authenticated principal to the use cases. The HTTP adapter
/// fills it from the JWT; tests fill it with a literal id. BR-11 is enforced by
/// comparing <see cref="Id"/> against <c>Contact.OwnerId</c>.
/// </summary>
public interface ICurrentUser
{
    Guid Id { get; }

    string Email { get; }

    bool IsAuthenticated { get; }
}
