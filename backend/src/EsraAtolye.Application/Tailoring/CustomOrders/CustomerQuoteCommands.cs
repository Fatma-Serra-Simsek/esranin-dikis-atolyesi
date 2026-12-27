using EsraAtolye.Application.Catalog;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Domain.Common;
using EsraAtolye.Domain.Tailoring;

namespace EsraAtolye.Application.Tailoring.CustomOrders;

/// <summary>Müşteri teklifi onaylar (approveCustomOrderQuote; g7-02). Süresi dolmuş teklif 409 Tailoring.QuoteExpired.</summary>
public sealed record ApproveCustomOrderQuoteCommand(Guid UserId, Guid OrderId) : ICommand<Result<CustomOrderDetailDto>>;

/// <summary>Müşteri teklifi reddeder (rejectCustomOrderQuote; g7-02).</summary>
public sealed record RejectCustomOrderQuoteCommand(Guid UserId, Guid OrderId) : ICommand<Result<CustomOrderDetailDto>>;

internal sealed class ApproveCustomOrderQuoteCommandHandler(
    ICustomOrderRepository repository,
    ICustomOrderQueries queries,
    IFabricLookup fabricLookup,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<ApproveCustomOrderQuoteCommand, Result<CustomOrderDetailDto>>
{
    public Task<Result<CustomOrderDetailDto>> Handle(ApproveCustomOrderQuoteCommand command, CancellationToken cancellationToken) =>
        CustomerQuoteDecision.ApplyAsync(
            repository, queries, fabricLookup, unitOfWork, command.UserId, command.OrderId,
            (order, now) => order.Approve(command.UserId, now),
            timeProvider, cancellationToken);
}

internal sealed class RejectCustomOrderQuoteCommandHandler(
    ICustomOrderRepository repository,
    ICustomOrderQueries queries,
    IFabricLookup fabricLookup,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<RejectCustomOrderQuoteCommand, Result<CustomOrderDetailDto>>
{
    public Task<Result<CustomOrderDetailDto>> Handle(RejectCustomOrderQuoteCommand command, CancellationToken cancellationToken) =>
        CustomerQuoteDecision.ApplyAsync(
            repository, queries, fabricLookup, unitOfWork, command.UserId, command.OrderId,
            (order, now) => order.Reject(command.UserId, now),
            timeProvider, cancellationToken);
}

internal static class CustomerQuoteDecision
{
    public static async Task<Result<CustomOrderDetailDto>> ApplyAsync(
        ICustomOrderRepository repository,
        ICustomOrderQueries queries,
        IFabricLookup fabricLookup,
        IUnitOfWork unitOfWork,
        Guid userId,
        Guid orderId,
        Func<CustomOrder, DateTimeOffset, Result> decide,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var order = await repository.GetByIdAsync(orderId, cancellationToken);
        if (order is null || order.UserId != userId)
        {
            // Başkasının siparişi 404 (sözleşme).
            return Result.Failure<CustomOrderDetailDto>(TailoringErrors.CustomOrderNotFound);
        }

        var result = decide(order, timeProvider.GetUtcNow());
        if (result.IsFailure)
        {
            return Result.Failure<CustomOrderDetailDto>(result.Error);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var data = await queries.GetDetailForUserAsync(orderId, userId, cancellationToken);
        var fabric = await fabricLookup.GetAsync(data!.Design.FabricId, cancellationToken);
        return Result.Success(CustomOrderMapper.ToDetail(data.Order, data.Design, data.Template, fabric?.Name ?? string.Empty));
    }
}
