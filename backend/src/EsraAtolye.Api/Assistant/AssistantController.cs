using EsraAtolye.Api.Common;
using EsraAtolye.Application.Assistant;
using EsraAtolye.Application.Common.Messaging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EsraAtolye.Api.Assistant;

/// <summary>Demo asistan sohbeti (g8-04, FR-9.1). Giriş isteğe bağlıdır.</summary>
[ApiController]
[Route("api/assistant")]
[Tags("Assistant")]
[AllowAnonymous]
public sealed class AssistantController(IDispatcher dispatcher) : ControllerBase
{
    [HttpPost("chat")]
    [EndpointName("chatWithAssistant")]
    [EnableRateLimiting(AssistantSetup.ChatRateLimitPolicy)]
    [Produces("text/event-stream")]
    [ProducesResponseType<string>(StatusCodes.Status200OK, "text/event-stream")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable, "application/problem+json")]
    public async Task<IActionResult> Chat(ChatRequest request, CancellationToken cancellationToken)
    {
        var result = await dispatcher.Send(
            new ChatWithAssistantCommand(request.Message, request.ToHistory()),
            cancellationToken);

        return result.IsSuccess ? new AssistantStreamResult(result.Value) : result.Error.ToProblem();
    }
}
