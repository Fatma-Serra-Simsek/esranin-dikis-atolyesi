using System.IdentityModel.Tokens.Jwt;
using EsraAtolye.Api.Common;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Identity;
using EsraAtolye.Application.Ordering.Shipping;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EsraAtolye.Api.Ordering;

/// <summary>Kargo ücreti ve ücretsiz kargo eşiği (g7-04).</summary>
[ApiController]
[Route("api/workshop/shipping-settings")]
[Tags("Ordering")]
[Authorize(Policy = "WorkshopOnly")]
public sealed class WorkshopShippingSettingsController(IDispatcher dispatcher) : ControllerBase
{
    [HttpGet]
    [EndpointName("getShippingSettings")]
    [ProducesResponseType<ShippingSettingsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await dispatcher.Query(new GetShippingSettingsQuery(), cancellationToken);
        return result.ToActionResult(dto => Ok(ShippingSettingsResponse.FromDto(dto)));
    }

    [HttpPut]
    [EndpointName("updateShippingSettings")]
    [ProducesResponseType<ShippingSettingsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Update(UpdateShippingSettingsRequest request, CancellationToken cancellationToken)
    {
        var sub = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (!Guid.TryParse(sub, out var userId))
        {
            return IdentityErrors.InvalidSession.ToProblem();
        }

        var result = await dispatcher.Send(
            new UpdateShippingSettingsCommand(userId, request.ShippingFee, request.FreeShippingThreshold),
            cancellationToken);
        return result.ToActionResult(dto => Ok(ShippingSettingsResponse.FromDto(dto)));
    }
}
