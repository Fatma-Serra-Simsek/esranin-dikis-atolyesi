using EsraAtolye.Application.Catalog;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Domain.Cart;
using EsraAtolye.Domain.Common;
using FluentValidation;
using CartEntity = EsraAtolye.Domain.Cart.Cart;

namespace EsraAtolye.Application.Cart;

public sealed record UpdateCartItemCommand(
    Guid? UserId,
    string? GuestToken,
    Guid ItemId,
    int Quantity) : ICommand<Result<CartDto>>;

internal sealed class UpdateCartItemCommandValidator : AbstractValidator<UpdateCartItemCommand>
{
    public UpdateCartItemCommandValidator()
    {
        RuleFor(x => x.ItemId)
            .NotEmpty().WithMessage("Sepet kalemi belirtilmelidir.");

        RuleFor(x => x.Quantity)
            .GreaterThanOrEqualTo(CartEntity.MinQuantity).WithMessage("Adet en az 1 olmalıdır.")
            .LessThanOrEqualTo(CartEntity.MaxQuantity).WithMessage("Bir üründen en fazla 10 adet ekleyebilirsiniz.");
    }
}

internal sealed class UpdateCartItemCommandHandler(
    ICartRepository cartRepository,
    IProductVariantLookup variantLookup,
    CartResponseBuilder responseBuilder,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<UpdateCartItemCommand, Result<CartDto>>
{
    public async Task<Result<CartDto>> Handle(
        UpdateCartItemCommand command,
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

        var item = cart.Items.FirstOrDefault(i => i.Id == command.ItemId);
        if (item is null)
        {
            return Result.Failure<CartDto>(CartErrors.ItemNotFound);
        }

        var now = timeProvider.GetUtcNow();

        if (item.Kind != CartItemKind.Product || !item.ProductVariantId.HasValue)
        {
            return Result.Failure<CartDto>(CartErrors.ProductUnavailable);
        }

        var variants = await variantLookup.GetByIdsAsync([item.ProductVariantId.Value], cancellationToken);
        if (!variants.TryGetValue(item.ProductVariantId.Value, out var variant) || !variant.IsAvailable)
        {
            cart.RemoveItem(command.ItemId, now);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Failure<CartDto>(CartErrors.ProductUnavailable);
        }

        var updateResult = cart.UpdateQuantity(command.ItemId, command.Quantity, variant.StockQuantity, now);
        if (updateResult.IsFailure)
        {
            return Result.Failure<CartDto>(updateResult.Error);
        }

        var (dto, _) = await responseBuilder.BuildAndPruneAsync(cart, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(dto);
    }
}
