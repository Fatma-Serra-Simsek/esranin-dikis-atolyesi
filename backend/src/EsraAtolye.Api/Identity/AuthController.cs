using System.IdentityModel.Tokens.Jwt;
using EsraAtolye.Api.Common;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Identity;
using EsraAtolye.Application.Identity.GetCurrentUser;
using EsraAtolye.Application.Identity.Login;
using EsraAtolye.Application.Identity.Register;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EsraAtolye.Api.Identity;

[ApiController]
[Route("api/auth")]
[Tags("Identity")]
public sealed class AuthController(IDispatcher dispatcher) : ControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    [EndpointName("register")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var result = await dispatcher.Send(
            new RegisterCommand(request.Email, request.Password, request.FullName, request.Phone),
            cancellationToken);

        return result.ToActionResult(dto => StatusCode(StatusCodes.Status201Created, AuthResponse.FromDto(dto)));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EndpointName("login")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await dispatcher.Send(
            new LoginCommand(request.Email, request.Password),
            cancellationToken);

        return result.ToActionResult(dto => Ok(AuthResponse.FromDto(dto)));
    }

    [HttpGet("me")]
    [Authorize]
    [EndpointName("getCurrentUser")]
    [ProducesResponseType<CurrentUserResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetCurrentUser(CancellationToken cancellationToken)
    {
        var sub = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (!Guid.TryParse(sub, out var userId))
        {
            return IdentityErrors.InvalidSession.ToProblem();
        }

        var result = await dispatcher.Query(new GetCurrentUserQuery(userId), cancellationToken);
        return result.ToActionResult(dto => Ok(CurrentUserResponse.FromDto(dto)));
    }
}
