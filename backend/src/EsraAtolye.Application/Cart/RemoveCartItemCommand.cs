using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Domain.Cart;
using EsraAtolye.Domain.Common;

namespace EsraAtolye.Application.Cart;

public sealed record RemoveCartItemCommand(
    Guid? UserId,
    string? GuestToken,
    Guid ItemId) : ICommand<Result<CartDto>>;

internal sealed class RemoveCartItemCommandHandler(
    ICartRepository cartRepository,
    CartResponseBuilder responseBuilder,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<RemoveCartItemCommand, Result<CartDto>>
{
    public async Task<Result<CartDto>> Handle(
        RemoveCartItemCommand command,
        CancellationToken cancellationToken)
    {
        var cart = command.UserId.HasValue
            ? await cartRepository.GetByUserIdAsync(command.UserId.Value, cancellationToken)
            : !string.IsNullOrWhiteSpace(command.GuestToken)
                ? await cartRepository.GetByGuestTokenAsync(command.GuestToken.Trim(), cancellationToken)
                : null;

        if (cart is null)
        {
            return Result.Failure<CartDto>(CartErrors.ItemNotFound);
        }

        var removeResult = cart.RemoveItem(command.ItemId, timeProvider.GetUtcNow());
        if (removeResult.IsFailure)
        {
            return Result.Failure<CartDto>(removeResult.Error);
        }

        var (dto, _) = await responseBuilder.BuildAndPruneAsync(cart, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(dto);
    }
}
