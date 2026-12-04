using Agenda.Api.Contracts;
using Agenda.Application.Ports;
using Agenda.Application.Users.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Agenda.Api.Controllers;

/// <summary>Registration and login. Issues the bearer token the SPA sends back.</summary>
[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public sealed class AuthController(ISender sender, ICurrentUser currentUser) : ControllerBase
{
    /// <summary>Creates an account and returns a token for it.</summary>
    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthenticationDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<AuthenticationDto>> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(request.ToCommand(), cancellationToken);

        return StatusCode(StatusCodes.Status201Created, result);
    }

    /// <summary>Exchanges e-mail and password for a bearer token.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthenticationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthenticationDto>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
        => Ok(await sender.Send(request.ToCommand(), cancellationToken));

    /// <summary>Echoes the authenticated principal; used by the SPA to validate a stored token.</summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<object> Me() => Ok(new
    {
        userId = currentUser.Id,
        email = currentUser.Email,
    });
}
