using System.IdentityModel.Tokens.Jwt;
using EsraAtolye.Api.Common;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Paging;
using EsraAtolye.Application.Identity;
using EsraAtolye.Application.Ordering.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EsraAtolye.Api.Ordering;

[ApiController]
[Route("api/orders")]
[Tags("Ordering")]
[Authorize]
public sealed class OrdersController(IDispatcher dispatcher) : ControllerBase
{
    [HttpGet]
    [EndpointName("listOrders")]
    [ProducesResponseType<OrderPageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ListOrders(
        [FromQuery] int page = PagingRules.DefaultPage,
        [FromQuery] int pageSize = PagingRules.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
        {
            return IdentityErrors.InvalidSession.ToProblem();
        }

        var result = await dispatcher.Query(new ListOrdersQuery(userId, page, pageSize), cancellationToken);
        return result.ToActionResult(dto => Ok(OrderPageResponse.FromDto(dto)));
    }

    [HttpGet("{id:guid}")]
    [EndpointName("getOrder")]
    [ProducesResponseType<OrderDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOrder(Guid id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return IdentityErrors.InvalidSession.ToProblem();
        }

        var result = await dispatcher.Query(new GetOrderQuery(userId, id), cancellationToken);
        return result.ToActionResult(dto => Ok(OrderDetailResponse.FromDto(dto)));
    }

    private bool TryGetUserId(out Guid userId)
    {
        var sub = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        return Guid.TryParse(sub, out userId);
    }
}
