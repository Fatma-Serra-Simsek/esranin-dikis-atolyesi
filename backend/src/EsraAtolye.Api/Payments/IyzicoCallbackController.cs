using EsraAtolye.Api.Common;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EsraAtolye.Api.Payments;

[ApiController]
[Route("api/payments/iyzico")]
[Tags("Payments")]
public sealed class IyzicoCallbackController(IDispatcher dispatcher) : ControllerBase
{
    [HttpPost("callback")]
    [AllowAnonymous]
    [Consumes("application/x-www-form-urlencoded")]
    [EndpointName("handleIyzicoCallback")]
    [ProducesResponseType(StatusCodes.Status302Found)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> HandleCallback(
        [FromForm(Name = "token")] string? token,
        CancellationToken cancellationToken)
    {
        var clientIp = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
        var result = await dispatcher.Send(
            new HandlePaymentCallbackCommand(token ?? string.Empty, clientIp),
            cancellationToken);

        return result.ToActionResult(redirect => Redirect(redirect.RedirectUrl));
    }
}
