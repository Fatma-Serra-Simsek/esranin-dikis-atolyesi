using EsraAtolye.Api.Common;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Ordering.Workshop;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EsraAtolye.Api.Ordering;

/// <summary>Panel özet kartları (g7-11).</summary>
[ApiController]
[Route("api/workshop/summary")]
[Tags("Ordering")]
[Authorize(Policy = "WorkshopOnly")]
public sealed class WorkshopSummaryController(IDispatcher dispatcher) : ControllerBase
{
    [HttpGet]
    [EndpointName("getWorkshopSummary")]
    [ProducesResponseType<WorkshopSummaryResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await dispatcher.Query(new GetWorkshopSummaryQuery(), cancellationToken);
        return result.ToActionResult(dto => Ok(WorkshopSummaryResponse.FromDto(dto)));
    }
}
