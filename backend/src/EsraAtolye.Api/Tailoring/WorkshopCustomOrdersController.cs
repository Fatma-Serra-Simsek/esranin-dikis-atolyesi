using System.IdentityModel.Tokens.Jwt;
using EsraAtolye.Api.Common;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Paging;
using EsraAtolye.Application.Identity;
using EsraAtolye.Application.Tailoring.CustomOrders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EsraAtolye.Api.Tailoring;

/// <summary>Esra panelindeki teklif talepleri ve özel siparişler (g7-01, g7-03). Loglara ölçü ve adres yazılmaz.</summary>
[ApiController]
[Route("api/workshop")]
[Tags("Tailoring")]
[Authorize(Policy = "WorkshopOnly")]
public sealed class WorkshopCustomOrdersController(IDispatcher dispatcher) : ControllerBase
{
    [HttpGet("quote-requests")]
    [EndpointName("listWorkshopQuoteRequests")]
    [ProducesResponseType<WorkshopCustomOrderPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListQuoteRequests(
        [FromQuery(Name = "status")] string[]? status = null,
        [FromQuery] int page = PagingRules.DefaultPage,
        [FromQuery] int pageSize = PagingRules.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var result = await dispatcher.Query(new ListWorkshopQuoteRequestsQuery(status, page, pageSize), cancellationToken);
        return result.ToActionResult(dto => Ok(WorkshopCustomOrderPageResponse.FromDto(dto)));
    }

    [HttpGet("custom-orders/{id:guid}")]
    [EndpointName("getWorkshopCustomOrder")]
    [ProducesResponseType<WorkshopCustomOrderDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCustomOrder(Guid id, CancellationToken cancellationToken)
    {
        var result = await dispatcher.Query(new GetWorkshopCustomOrderQuery(id), cancellationToken);
        return result.ToActionResult(dto => Ok(WorkshopCustomOrderDetailResponse.FromDto(dto)));
    }

    [HttpPost("custom-orders/{id:guid}/quote")]
    [EndpointName("createWorkshopQuote")]
    [ProducesResponseType<QuoteResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateQuote(Guid id, CreateQuoteRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return IdentityErrors.InvalidSession.ToProblem();
        }

        var result = await dispatcher.Send(
            new CreateWorkshopQuoteCommand(id, userId, request.Price, request.DeliveryDays, request.Note),
            cancellationToken);
        return result.ToActionResult(dto => StatusCode(StatusCodes.Status201Created, QuoteResponse.FromDto(dto)));
    }

    [HttpPost("custom-orders/{id:guid}/status")]
    [EndpointName("updateWorkshopCustomOrderStatus")]
    [ProducesResponseType<WorkshopCustomOrderDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateStatus(Guid id, UpdateCustomOrderStatusRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return IdentityErrors.InvalidSession.ToProblem();
        }

        var result = await dispatcher.Send(
            new UpdateWorkshopCustomOrderStatusCommand(id, userId, request.Status, request.TrackingNo),
            cancellationToken);
        return result.ToActionResult(dto => Ok(WorkshopCustomOrderDetailResponse.FromDto(dto)));
    }

    private bool TryGetUserId(out Guid userId)
    {
        var sub = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        return Guid.TryParse(sub, out userId);
    }
}
