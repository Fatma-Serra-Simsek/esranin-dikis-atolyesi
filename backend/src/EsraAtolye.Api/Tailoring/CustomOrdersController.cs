using System.IdentityModel.Tokens.Jwt;
using EsraAtolye.Api.Common;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Paging;
using EsraAtolye.Application.Identity;
using EsraAtolye.Application.Measurement;
using EsraAtolye.Application.Tailoring.CustomOrders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EsraAtolye.Api.Tailoring;

/// <summary>Teklif talebi ve müşterinin özel siparişleri. Loglara ölçü ve adres yazılmaz.</summary>
[ApiController]
[Route("api/custom-orders")]
[Tags("Tailoring")]
[Authorize]
public sealed class CustomOrdersController(IDispatcher dispatcher) : ControllerBase
{
    [HttpPost]
    [EndpointName("createCustomOrder")]
    [ProducesResponseType<CustomOrderDetailResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateCustomOrder(CreateCustomOrderRequest request, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return IdentityErrors.InvalidSession.ToProblem();
        }

        var result = await dispatcher.Send(
            new CreateCustomOrderCommand(
                userId,
                request.TemplateId,
                request.FabricId,
                request.OptionIds,
                request.Measurements?.Select(m => new MeasurementValueDto(m.MeasurementCode, m.ValueCm)).ToArray()),
            cancellationToken);

        return result.ToActionResult(dto => StatusCode(StatusCodes.Status201Created, CustomOrderDetailResponse.FromDto(dto)));
    }

    [HttpGet]
    [EndpointName("listCustomOrders")]
    [ProducesResponseType<CustomOrderPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ListCustomOrders(
        [FromQuery] int page = PagingRules.DefaultPage,
        [FromQuery] int pageSize = PagingRules.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
        {
            return IdentityErrors.InvalidSession.ToProblem();
        }

        var result = await dispatcher.Query(new ListCustomOrdersQuery(userId, page, pageSize), cancellationToken);
        return result.ToActionResult(dto => Ok(CustomOrderPageResponse.FromDto(dto)));
    }

    [HttpGet("{id:guid}")]
    [EndpointName("getCustomOrder")]
    [ProducesResponseType<CustomOrderDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCustomOrder(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return IdentityErrors.InvalidSession.ToProblem();
        }

        var result = await dispatcher.Query(new GetCustomOrderQuery(userId, id), cancellationToken);
        return result.ToActionResult(dto => Ok(CustomOrderDetailResponse.FromDto(dto)));
    }

    [HttpPost("{id:guid}/approve")]
    [EndpointName("approveCustomOrderQuote")]
    [ProducesResponseType<CustomOrderDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ApproveQuote(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return IdentityErrors.InvalidSession.ToProblem();
        }

        var result = await dispatcher.Send(new ApproveCustomOrderQuoteCommand(userId, id), cancellationToken);
        return result.ToActionResult(dto => Ok(CustomOrderDetailResponse.FromDto(dto)));
    }

    [HttpPost("{id:guid}/reject")]
    [EndpointName("rejectCustomOrderQuote")]
    [ProducesResponseType<CustomOrderDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RejectQuote(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return IdentityErrors.InvalidSession.ToProblem();
        }

        var result = await dispatcher.Send(new RejectCustomOrderQuoteCommand(userId, id), cancellationToken);
        return result.ToActionResult(dto => Ok(CustomOrderDetailResponse.FromDto(dto)));
    }

    private bool TryGetUserId(out Guid userId)
    {
        var sub = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        return Guid.TryParse(sub, out userId);
    }
}
