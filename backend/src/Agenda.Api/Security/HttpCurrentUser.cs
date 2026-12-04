using System.Security.Claims;
using Agenda.Application.Ports;

namespace Agenda.Api.Security;

/// <summary>
/// Driving adapter for the <see cref="ICurrentUser"/> port: reads the principal
/// that the JWT middleware put on the request. The application layer never sees
/// <c>HttpContext</c>.
/// </summary>
internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public Guid Id =>
        Guid.TryParse(
            Principal?.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? Principal?.FindFirstValue("sub"),
            out var id)
            ? id
            : Guid.Empty;

    public string Email =>
        Principal?.FindFirstValue(ClaimTypes.Email)
        ?? Principal?.FindFirstValue("email")
        ?? string.Empty;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true && Id != Guid.Empty;
}
