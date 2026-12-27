using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Application.Tailoring.CustomOrders;
using EsraAtolye.Domain.Cart;
using EsraAtolye.Domain.Common;
using EsraAtolye.Domain.Tailoring;
using FluentValidation;
using CartEntity = EsraAtolye.Domain.Cart.Cart;

namespace EsraAtolye.Application.Cart;

/// <summary>
/// Onaylanan özel siparişi kullanıcının sepetine ekler (addCustomOrderToCart; g7-02). Misafir sepetine eklenmez.
/// Sipariş kullanıcının değilse ya da yoksa 404, Approved değilse 409 Cart.CustomOrderNotApproved,
/// zaten sepetteyse 409 Cart.CustomOrderAlreadyInCart. Satır: adet 1, birim fiyat son teklifin fiyatı.
/// </summary>
public sealed record AddCustomOrderToCartCommand(Guid UserId, Guid CustomOrderId) : ICommand<Result<CartDto>>;

internal sealed class AddCustomOrderToCartCommandValidator : AbstractValidator<AddCustomOrderToCartCommand>
{
    public AddCustomOrderToCartCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.CustomOrderId).NotEmpty().WithMessage("Özel sipariş seçilmelidir.");
    }
}

internal sealed class AddCustomOrderToCartCommandHandler(
    ICartRepository cartRepository,
    ICustomOrderCartInfo customOrderCartInfo,
    CartResponseBuilder responseBuilder,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<AddCustomOrderToCartCommand, Result<CartDto>>
{
    public async Task<Result<CartDto>> Handle(AddCustomOrderToCartCommand command, CancellationToken cancellationToken)
    {
        var infos = await customOrderCartInfo.GetAsync([command.CustomOrderId], cancellationToken);
        if (!infos.TryGetValue(command.CustomOrderId, out var info) || info.UserId != command.UserId)
        {
            return Result.Failure<CartDto>(TailoringErrors.CustomOrderNotFound);
        }

        if (!info.IsPurchasableBy(command.UserId))
        {
            return Result.Failure<CartDto>(CartErrors.CustomOrderNotApproved);
        }

        var now = timeProvider.GetUtcNow();
        var cart = await cartRepository.GetByUserIdAsync(command.UserId, cancellationToken);
        var isNewCart = cart is null;
        cart ??= CartEntity.CreateForUser(command.UserId, now);

        var addResult = cart.AddCustomOrder(command.CustomOrderId, now);
        if (addResult.IsFailure)
        {
            return Result.Failure<CartDto>(addResult.Error);
        }

        if (isNewCart)
        {
            cartRepository.Add(cart);
        }

        var (dto, _) = await responseBuilder.BuildAndPruneAsync(cart, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success(dto);
    }
}
