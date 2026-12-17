using EsraAtolye.Application.Catalog;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Domain.Cart;
using EsraAtolye.Domain.Common;
using FluentValidation;
using CartEntity = EsraAtolye.Domain.Cart.Cart;

namespace EsraAtolye.Application.Cart;

public sealed record AddCartItemCommand(
    Guid? UserId,
    string? GuestToken,
    Guid ProductVariantId,
    int Quantity) : ICommand<Result<CartMutationDto>>;

internal sealed class AddCartItemCommandValidator : AbstractValidator<AddCartItemCommand>
{
    public AddCartItemCommandValidator()
    {
        RuleFor(x => x.ProductVariantId)
            .NotEmpty().WithMessage("Ürün bedeni seçilmelidir.");

        RuleFor(x => x.Quantity)
            .GreaterThanOrEqualTo(CartEntity.MinQuantity).WithMessage("Adet en az 1 olmalıdır.")
            .LessThanOrEqualTo(CartEntity.MaxQuantity).WithMessage("Bir üründen en fazla 10 adet ekleyebilirsiniz.");
    }
}

internal sealed class AddCartItemCommandHandler(
    ICartRepository cartRepository,
    IProductVariantLookup variantLookup,
    IGuestTokenGenerator guestTokenGenerator,
    CartResponseBuilder responseBuilder,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<AddCartItemCommand, Result<CartMutationDto>>
{
    public async Task<Result<CartMutationDto>> Handle(
        AddCartItemCommand command,
        CancellationToken cancellationToken)
    {
        var variants = await variantLookup.GetByIdsAsync([command.ProductVariantId], cancellationToken);
        if (!variants.TryGetValue(command.ProductVariantId, out var variant))
        {
            return Result.Failure<CartMutationDto>(CartErrors.VariantNotFound);
        }

        if (!variant.IsAvailable)
        {
            return Result.Failure<CartMutationDto>(CartErrors.ProductUnavailable);
        }

        var now = timeProvider.GetUtcNow();
        CartEntity? cart;
        string? newGuestToken = null;
        var isNewCart = false;

        if (command.UserId.HasValue)
        {
            cart = await cartRepository.GetByUserIdAsync(command.UserId.Value, cancellationToken);
            if (cart is null)
            {
                cart = CartEntity.CreateForUser(command.UserId.Value, now);
                isNewCart = true;
            }
        }
        else
        {
            cart = !string.IsNullOrWhiteSpace(command.GuestToken)
                ? await cartRepository.GetByGuestTokenAsync(command.GuestToken.Trim(), cancellationToken)
                : null;

            if (cart is null)
            {
                newGuestToken = guestTokenGenerator.Generate();
                cart = CartEntity.CreateForGuest(newGuestToken, now);
                isNewCart = true;
            }
        }

        var addResult = cart.AddItem(command.ProductVariantId, command.Quantity, variant.StockQuantity, now);
        if (addResult.IsFailure)
        {
            return Result.Failure<CartMutationDto>(addResult.Error);
        }

        if (isNewCart)
        {
            cartRepository.Add(cart);
        }

        var (dto, _) = await responseBuilder.BuildAndPruneAsync(cart, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(new CartMutationDto(dto, newGuestToken));
    }
}
