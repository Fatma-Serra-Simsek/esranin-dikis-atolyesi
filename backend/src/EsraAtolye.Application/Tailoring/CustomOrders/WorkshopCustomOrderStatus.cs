using EsraAtolye.Application.Catalog;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Application.Identity;
using EsraAtolye.Application.Ordering.Refunds;
using EsraAtolye.Domain.Common;
using EsraAtolye.Domain.Tailoring;
using FluentValidation;

namespace EsraAtolye.Application.Tailoring.CustomOrders;

// ---------------------------------------------------------------------------------------------------------------
// updateWorkshopCustomOrderStatus (g7-03)
// ---------------------------------------------------------------------------------------------------------------

public sealed record UpdateWorkshopCustomOrderStatusCommand(
    Guid OrderId,
    Guid ChangedBy,
    string? Status,
    string? TrackingNo) : ICommand<Result<WorkshopCustomOrderDetailDto>>;

internal sealed class UpdateWorkshopCustomOrderStatusCommandValidator : AbstractValidator<UpdateWorkshopCustomOrderStatusCommand>
{
    public UpdateWorkshopCustomOrderStatusCommandValidator()
    {
        RuleFor(x => x.ChangedBy).NotEmpty();
        RuleFor(x => x.Status)
            .Must(s => Enum.TryParse<CustomOrderStatus>(s, ignoreCase: false, out _))
            .WithMessage("Geçersiz durum.");

        When(x => x.Status == nameof(CustomOrderStatus.Shipped), () =>
        {
            RuleFor(x => x.TrackingNo)
                .Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Kargo takip numarası zorunlu.")
                .Must(t => t is null || t.Trim().Length is >= WorkshopCustomOrderRules.MinTrackingNoLength and <= WorkshopCustomOrderRules.MaxTrackingNoLength)
                .WithMessage("Kargo takip numarası 3 ile 40 karakter arasında olmalı.");
        });
    }
}

internal sealed class UpdateWorkshopCustomOrderStatusCommandHandler(
    ICustomOrderRepository repository,
    ICustomOrderQueries queries,
    IFabricLookup fabricLookup,
    IUserContactLookup userContactLookup,
    IOrderItemRefund orderItemRefund,
    EsraAtolye.Application.Ordering.Orders.IOrderReader orderReader,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<UpdateWorkshopCustomOrderStatusCommand, Result<WorkshopCustomOrderDetailDto>>
{
    public async Task<Result<WorkshopCustomOrderDetailDto>> Handle(
        UpdateWorkshopCustomOrderStatusCommand command,
        CancellationToken cancellationToken)
    {
        var order = await repository.GetByIdAsync(command.OrderId, cancellationToken);
        if (order is null)
        {
            return Result.Failure<WorkshopCustomOrderDetailDto>(TailoringErrors.CustomOrderNotFound);
        }

        var target = Enum.Parse<CustomOrderStatus>(command.Status!);
        var now = timeProvider.GetUtcNow();

        Result result;
        switch (target)
        {
            case CustomOrderStatus.Cutting:
                result = order.StartCutting(command.ChangedBy, now);
                break;
            case CustomOrderStatus.Sewing:
                result = order.StartSewing(command.ChangedBy, now);
                break;
            case CustomOrderStatus.Shipped:
                result = order.Ship(command.TrackingNo?.Trim(), command.ChangedBy, now);
                break;
            case CustomOrderStatus.Completed:
                result = order.Complete(command.ChangedBy, now);
                break;
            case CustomOrderStatus.Cancelled:
                // Panelden iptal yalnızca Paid durumunda (BR-06). Önce iade, sonra iptal; iade başarısızsa sipariş değişmez.
                if (order.Status != CustomOrderStatus.Paid)
                {
                    return Result.Failure<WorkshopCustomOrderDetailDto>(TailoringErrors.InvalidStatusTransition);
                }

                var refund = await orderItemRefund.RefundCustomOrderAsync(order.Id, cancellationToken);
                if (refund.IsFailure)
                {
                    return Result.Failure<WorkshopCustomOrderDetailDto>(refund.Error);
                }

                result = order.Cancel(command.ChangedBy, now);
                break;
            default:
                return Result.Failure<WorkshopCustomOrderDetailDto>(TailoringErrors.InvalidStatusTransition);
        }

        if (result.IsFailure)
        {
            return Result.Failure<WorkshopCustomOrderDetailDto>(result.Error);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await WorkshopCustomOrderDetailLoader.LoadAsync(queries, fabricLookup, userContactLookup, orderReader, order.Id, cancellationToken);
    }
}
