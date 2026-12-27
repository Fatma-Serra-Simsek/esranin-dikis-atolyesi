using EsraAtolye.Api.Common;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Paging;
using EsraAtolye.Application.Ordering.Workshop;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EsraAtolye.Api.Ordering;

/// <summary>Esra panelindeki hazır ürün siparişleri (g7-03). Loglara adres yazılmaz.</summary>
[ApiController]
[Route("api/workshop/orders")]
[Tags("Ordering")]
[Authorize(Policy = "WorkshopOnly")]
public sealed class WorkshopOrdersController(IDispatcher dispatcher) : ControllerBase
{
    [HttpGet]
    [EndpointName("listWorkshopOrders")]
    [ProducesResponseType<WorkshopOrderPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListOrders(
        [FromQuery] string? status = null,
        [FromQuery] int page = PagingRules.DefaultPage,
        [FromQuery] int pageSize = PagingRules.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var result = await dispatcher.Query(new ListWorkshopOrdersQuery(status, page, pageSize), cancellationToken);
        return result.ToActionResult(dto => Ok(WorkshopOrderPageResponse.FromDto(dto)));
    }

    [HttpGet("{id:guid}")]
    [EndpointName("getWorkshopOrder")]
    [ProducesResponseType<WorkshopOrderDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOrder(Guid id, CancellationToken cancellationToken)
    {
        var result = await dispatcher.Query(new GetWorkshopOrderQuery(id), cancellationToken);
        return result.ToActionResult(dto => Ok(WorkshopOrderDetailResponse.FromDto(dto)));
    }

    [HttpPost("{id:guid}/status")]
    [EndpointName("updateWorkshopOrderStatus")]
    [ProducesResponseType<OrderDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateStatus(Guid id, UpdateOrderStatusRequest request, CancellationToken cancellationToken)
    {
        var result = await dispatcher.Send(new UpdateWorkshopOrderStatusCommand(id, request.Status, request.TrackingNo), cancellationToken);
        return result.ToActionResult(dto => Ok(OrderDetailResponse.FromDto(dto)));
    }
}
