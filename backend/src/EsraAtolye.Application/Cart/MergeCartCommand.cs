using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Domain.Cart;
using EsraAtolye.Domain.Common;
using FluentValidation;
using CartEntity = EsraAtolye.Domain.Cart.Cart;

namespace EsraAtolye.Application.Cart;

public sealed record MergeCartCommand(Guid UserId, string GuestToken) : ICommand<Result<CartDto>>;

internal sealed class MergeCartCommandValidator : AbstractValidator<MergeCartCommand>
{
    public MergeCartCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.GuestToken)
            .NotEmpty().WithMessage("X-Guest-Token başlığı zorunludur.");
    }
}

internal sealed class MergeCartCommandHandler(
    ICartRepository cartRepository,
    CartResponseBuilder responseBuilder,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<MergeCartCommand, Result<CartDto>>
{
    public async Task<Result<CartDto>> Handle(MergeCartCommand command, CancellationToken cancellationToken)
    {
        var guestCart = await cartRepository.GetByGuestTokenAsync(command.GuestToken.Trim(), cancellationToken);
        if (guestCart is null)
        {
            return Result.Failure<CartDto>(CartErrors.NotFound);
        }

        var now = timeProvider.GetUtcNow();
        var userCart = await cartRepository.GetByUserIdAsync(command.UserId, cancellationToken);
        if (userCart is null)
        {
            userCart = CartEntity.CreateForUser(command.UserId, now);
            cartRepository.Add(userCart);
        }

        userCart.MergeFrom(guestCart, now);
        cartRepository.Remove(guestCart);

        var (dto, _) = await responseBuilder.BuildAndPruneAsync(userCart, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(dto);
    }
}
