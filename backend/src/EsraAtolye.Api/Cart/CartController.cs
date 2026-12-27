using System.IdentityModel.Tokens.Jwt;
using EsraAtolye.Api.Common;
using EsraAtolye.Application.Cart;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EsraAtolye.Api.Cart;

[ApiController]
[Route("api/cart")]
[Tags("Cart")]
public sealed class CartController(IDispatcher dispatcher) : ControllerBase
{
    public const string GuestTokenHeaderName = "X-Guest-Token";

    [HttpGet]
    [AllowAnonymous]
    [EndpointName("getCart")]
    [ProducesResponseType<CartResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCart(
        [FromHeader(Name = GuestTokenHeaderName)] string? guestToken = null,
        CancellationToken cancellationToken = default)
    {
        var userId = TryGetUserId();
        var effectiveGuestToken = userId.HasValue ? null : guestToken;

        var result = await dispatcher.Query(new GetCartQuery(userId, effectiveGuestToken), cancellationToken);
        return result.ToActionResult(dto => Ok(CartResponse.FromDto(dto)));
    }

    [HttpPost("items")]
    [AllowAnonymous]
    [EndpointName("addCartItem")]
    [ProducesResponseType<CartResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddCartItem(
        AddCartItemRequest request,
        [FromHeader(Name = GuestTokenHeaderName)] string? guestToken = null,
        CancellationToken cancellationToken = default)
    {
        var userId = TryGetUserId();
        var effectiveGuestToken = userId.HasValue ? null : guestToken;

        var result = await dispatcher.Send(
            new AddCartItemCommand(userId, effectiveGuestToken, request.ProductVariantId, request.Quantity),
            cancellationToken);

        return result.ToActionResult(dto =>
        {
            if (!string.IsNullOrEmpty(dto.NewGuestToken))
            {
                Response.Headers[GuestTokenHeaderName] = dto.NewGuestToken;
            }

            return Ok(CartResponse.FromDto(dto.Cart));
        });
    }

    [HttpPatch("items/{itemId:guid}")]
    [AllowAnonymous]
    [EndpointName("updateCartItem")]
    [ProducesResponseType<CartResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateCartItem(
        Guid itemId,
        UpdateCartItemRequest request,
        [FromHeader(Name = GuestTokenHeaderName)] string? guestToken = null,
        CancellationToken cancellationToken = default)
    {
        var userId = TryGetUserId();
        var effectiveGuestToken = userId.HasValue ? null : guestToken;

        var result = await dispatcher.Send(
            new UpdateCartItemCommand(userId, effectiveGuestToken, itemId, request.Quantity),
            cancellationToken);

        return result.ToActionResult(dto => Ok(CartResponse.FromDto(dto)));
    }

    [HttpDelete("items/{itemId:guid}")]
    [AllowAnonymous]
    [EndpointName("removeCartItem")]
    [ProducesResponseType<CartResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveCartItem(
        Guid itemId,
        [FromHeader(Name = GuestTokenHeaderName)] string? guestToken = null,
        CancellationToken cancellationToken = default)
    {
        var userId = TryGetUserId();
        var effectiveGuestToken = userId.HasValue ? null : guestToken;

        var result = await dispatcher.Send(
            new RemoveCartItemCommand(userId, effectiveGuestToken, itemId),
            cancellationToken);

        return result.ToActionResult(dto => Ok(CartResponse.FromDto(dto)));
    }

    [HttpPost("custom-orders")]
    [Authorize]
    [EndpointName("addCustomOrderToCart")]
    [ProducesResponseType<CartResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddCustomOrderToCart(
        AddCustomOrderToCartRequest request,
        CancellationToken cancellationToken = default)
    {
        var userId = TryGetUserId();
        if (!userId.HasValue)
        {
            return IdentityErrors.InvalidSession.ToProblem();
        }

        var result = await dispatcher.Send(
            new AddCustomOrderToCartCommand(userId.Value, request.CustomOrderId),
            cancellationToken);

        return result.ToActionResult(dto => Ok(CartResponse.FromDto(dto)));
    }

    [HttpPost("merge")]
    [Authorize]
    [EndpointName("mergeCart")]
    [ProducesResponseType<CartResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MergeCart(
        [FromHeader(Name = GuestTokenHeaderName)] string? guestToken = null,
        CancellationToken cancellationToken = default)
    {
        var userId = TryGetUserId();
        if (!userId.HasValue)
        {
            return IdentityErrors.InvalidSession.ToProblem();
        }

        var result = await dispatcher.Send(
            new MergeCartCommand(userId.Value, guestToken ?? string.Empty),
            cancellationToken);

        return result.ToActionResult(dto => Ok(CartResponse.FromDto(dto)));
    }

    private Guid? TryGetUserId()
    {
        var sub = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        return Guid.TryParse(sub, out var userId) ? userId : null;
    }
}
