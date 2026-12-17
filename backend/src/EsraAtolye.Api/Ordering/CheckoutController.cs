using System.IdentityModel.Tokens.Jwt;
using EsraAtolye.Api.Common;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Identity;
using EsraAtolye.Application.Ordering.Checkout;
using EsraAtolye.Application.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EsraAtolye.Api.Ordering;

public sealed record CheckoutRequest(Guid AddressId, string? ShippingMode = null);

public sealed record PaymentInitResponse(
    Guid OrderId,
    Guid PaymentId,
    decimal Amount,
    string CheckoutFormContent)
{
    public static PaymentInitResponse FromDto(PaymentStartResult dto) =>
        new(dto.OrderId, dto.PaymentId, dto.Amount, dto.CheckoutFormContent);
}

[ApiController]
[Route("api/checkout")]
[Tags("Ordering")]
[Authorize]
public sealed class CheckoutController(IDispatcher dispatcher) : ControllerBase
{
    [HttpPost]
    [EndpointName("checkout")]
    [ProducesResponseType<PaymentInitResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Checkout(CheckoutRequest request, CancellationToken cancellationToken)
    {
        var sub = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        if (!Guid.TryParse(sub, out var userId))
        {
            return IdentityErrors.InvalidSession.ToProblem();
        }

        var clientIp = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
        var result = await dispatcher.Send(
            new CheckoutCommand(userId, request.AddressId, request.ShippingMode, clientIp),
            cancellationToken);

        return result.ToActionResult(dto =>
            StatusCode(StatusCodes.Status201Created, PaymentInitResponse.FromDto(dto)));
    }
}
