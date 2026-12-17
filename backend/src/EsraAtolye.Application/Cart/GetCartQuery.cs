using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Domain.Common;

namespace EsraAtolye.Application.Cart;

public sealed record GetCartQuery(Guid? UserId, string? GuestToken) : IQuery<Result<CartDto>>;

internal sealed class GetCartQueryHandler(
    ICartRepository cartRepository,
    CartResponseBuilder responseBuilder,
    IUnitOfWork unitOfWork) : IQueryHandler<GetCartQuery, Result<CartDto>>
{
    public async Task<Result<CartDto>> Handle(GetCartQuery query, CancellationToken cancellationToken)
    {
        var cart = query.UserId.HasValue
            ? await cartRepository.GetByUserIdAsync(query.UserId.Value, cancellationToken)
            : !string.IsNullOrWhiteSpace(query.GuestToken)
                ? await cartRepository.GetByGuestTokenAsync(query.GuestToken.Trim(), cancellationToken)
                : null;

        if (cart is null)
        {
            return Result.Success(responseBuilder.BuildEmpty());
        }

        var (dto, pruned) = await responseBuilder.BuildAndPruneAsync(cart, cancellationToken);
        if (pruned)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success(dto);
    }
}
