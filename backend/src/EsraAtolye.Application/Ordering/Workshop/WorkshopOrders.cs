using EsraAtolye.Application.Catalog;
using EsraAtolye.Application.Common.Logging;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Paging;
using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Application.Identity;
using EsraAtolye.Application.Ordering.Orders;
using EsraAtolye.Application.Ordering.Refunds;
using EsraAtolye.Application.Payments;
using EsraAtolye.Application.Tailoring.CustomOrders;
using EsraAtolye.Domain.Common;
using EsraAtolye.Domain.Ordering;
using EsraAtolye.Domain.Tailoring;
using FluentValidation;

namespace EsraAtolye.Application.Ordering.Workshop;

public sealed record WorkshopOrderCustomerDto(Guid Id, string FullName, string Email, string? Phone);

public sealed record WorkshopOrderSummaryDto(OrderSummaryDto Order, string CustomerName, string? TrackingNo, ShippingMode ShippingMode, bool WaitingForCustomOrder);

public sealed record WorkshopOrderDetailDto(OrderDetailDto Order, WorkshopOrderCustomerDto Customer, bool WaitingForCustomOrder);

/// <summary>
/// Together siparişinde hazır ürünler özel dikimi bekler (G7 ortak kararları): hazır ürün kısmı Paid ya da Preparing iken
/// siparişte iade edilmemiş ve henüz Shipped, Completed ya da Cancelled olmamış bir özel sipariş varsa true.
/// </summary>
internal sealed class CustomOrderWaitRule(ICustomOrderCartInfo customOrderCartInfo, IPaymentRefundService refundService)
{
    private static readonly CustomOrderStatus[] Released =
        [CustomOrderStatus.Shipped, CustomOrderStatus.Completed, CustomOrderStatus.Cancelled];

    public async Task<bool> IsWaitingAsync(OrderDetailDto order, CancellationToken cancellationToken)
    {
        if (order.ShippingMode != ShippingMode.Together
            || order.Status is not (OrderStatus.Paid or OrderStatus.Preparing)
            || order.Items.All(i => i.Kind != OrderItemKind.Product))
        {
            return false;
        }

        var customItems = order.Items.Where(i => i.Kind == OrderItemKind.CustomOrder && i.CustomOrderId.HasValue).ToArray();
        if (customItems.Length == 0)
        {
            return false;
        }

        var refunded = await refundService.GetRefundedItemRefsAsync(order.Id, cancellationToken);
        var activeIds = customItems
            .Where(i => !refunded.Contains(i.Id.ToString()))
            .Select(i => i.CustomOrderId!.Value)
            .ToArray();
        if (activeIds.Length == 0)
        {
            return false;
        }

        var infos = await customOrderCartInfo.GetAsync(activeIds, cancellationToken);
        return activeIds.Any(id => !infos.TryGetValue(id, out var info) || !Released.Contains(info.Status));
    }
}

// ---------------------------------------------------------------------------------------------------------------
// listWorkshopOrders, getWorkshopOrder (g7-03)
// ---------------------------------------------------------------------------------------------------------------

public sealed record ListWorkshopOrdersQuery(string? Status, int Page, int PageSize)
    : IQuery<Result<PagedResult<WorkshopOrderSummaryDto>>>;

internal sealed class ListWorkshopOrdersQueryValidator : AbstractValidator<ListWorkshopOrdersQuery>
{
    public ListWorkshopOrdersQueryValidator()
    {
        RuleFor(x => x.Page).MustBeValidPage();
        RuleFor(x => x.PageSize).MustBeValidPageSize();
        RuleFor(x => x.Status)
            .Must(s => s is null || Enum.TryParse<OrderStatus>(s, ignoreCase: false, out _))
            .WithMessage("Geçersiz durum filtresi.");
    }
}

internal sealed class ListWorkshopOrdersQueryHandler(
    IOrderQueries orderQueries,
    IUserContactLookup userContactLookup,
    CustomOrderWaitRule waitRule) : IQueryHandler<ListWorkshopOrdersQuery, Result<PagedResult<WorkshopOrderSummaryDto>>>
{
    public async Task<Result<PagedResult<WorkshopOrderSummaryDto>>> Handle(
        ListWorkshopOrdersQuery query,
        CancellationToken cancellationToken)
    {
        OrderStatus? status = query.Status is null ? null : Enum.Parse<OrderStatus>(query.Status);
        var page = await orderQueries.ListForWorkshopAsync(status, query.Page, query.PageSize, cancellationToken);
        var customers = await userContactLookup.GetByIdsAsync(page.Items.Select(o => o.UserId).Distinct().ToArray(), cancellationToken);

        var items = new List<WorkshopOrderSummaryDto>(page.Items.Count);
        foreach (var order in page.Items)
        {
            items.Add(new WorkshopOrderSummaryDto(
                new OrderSummaryDto(
                    order.Id,
                    order.OrderNo,
                    order.Status,
                    order.Total,
                    order.Items.Sum(i => i.Quantity),
                    order.Items.Select(i => i.ProductName).ToArray(),
                    order.CreatedAt),
                customers.TryGetValue(order.UserId, out var customer) ? customer.FullName : string.Empty,
                order.TrackingNo,
                order.ShippingMode,
                await waitRule.IsWaitingAsync(order, cancellationToken)));
        }

        return Result.Success(new PagedResult<WorkshopOrderSummaryDto>(items, page.Page, page.PageSize, page.TotalCount));
    }
}

public sealed record GetWorkshopOrderQuery(Guid OrderId) : IQuery<Result<WorkshopOrderDetailDto>>;

internal sealed class GetWorkshopOrderQueryHandler(
    IOrderReader orderReader,
    IUserContactLookup userContactLookup,
    CustomOrderWaitRule waitRule) : IQueryHandler<GetWorkshopOrderQuery, Result<WorkshopOrderDetailDto>>
{
    public Task<Result<WorkshopOrderDetailDto>> Handle(GetWorkshopOrderQuery query, CancellationToken cancellationToken) =>
        WorkshopOrderDetailLoader.LoadAsync(orderReader, userContactLookup, waitRule, query.OrderId, cancellationToken);
}

internal static class WorkshopOrderDetailLoader
{
    public static async Task<Result<WorkshopOrderDetailDto>> LoadAsync(
        IOrderReader orderReader,
        IUserContactLookup userContactLookup,
        CustomOrderWaitRule waitRule,
        Guid orderId,
        CancellationToken cancellationToken)
    {
        var order = await orderReader.GetByIdAsync(orderId, cancellationToken);
        if (order is null || order.PaidAt is null)
        {
            return Result.Failure<WorkshopOrderDetailDto>(OrderingErrors.OrderNotFound);
        }

        var contact = await userContactLookup.GetByIdAsync(order.UserId, cancellationToken);
        var customer = new WorkshopOrderCustomerDto(
            order.UserId,
            contact?.FullName ?? order.ShippingAddress.FullName,
            contact?.Email ?? string.Empty,
            !string.IsNullOrWhiteSpace(contact?.Phone) ? contact.Phone : order.ShippingAddress.Phone);

        return Result.Success(new WorkshopOrderDetailDto(order, customer, await waitRule.IsWaitingAsync(order, cancellationToken)));
    }
}

// ---------------------------------------------------------------------------------------------------------------
// updateWorkshopOrderStatus (g7-03): hazır ürün kısmının durumu
// ---------------------------------------------------------------------------------------------------------------

public sealed record UpdateWorkshopOrderStatusCommand(
    Guid OrderId,
    string? Status,
    string? TrackingNo) : ICommand<Result<OrderDetailDto>>;

internal sealed class UpdateWorkshopOrderStatusCommandValidator : AbstractValidator<UpdateWorkshopOrderStatusCommand>
{
    public UpdateWorkshopOrderStatusCommandValidator()
    {
        RuleFor(x => x.Status)
            .Must(s => Enum.TryParse<OrderStatus>(s, ignoreCase: false, out _))
            .WithMessage("Geçersiz durum.");

        When(x => x.Status == nameof(OrderStatus.Shipped), () =>
        {
            RuleFor(x => x.TrackingNo)
                .Must(t => !string.IsNullOrWhiteSpace(t)).WithMessage("Kargo takip numarası zorunlu.")
                .Must(t => t is null || t.Trim().Length is >= Order.MinTrackingNoLength and <= Order.MaxTrackingNoLength)
                .WithMessage("Kargo takip numarası 3 ile 40 karakter arasında olmalı.");
        });
    }
}

internal sealed class UpdateWorkshopOrderStatusCommandHandler(
    IOrderRepository orderRepository,
    IOrderReader orderReader,
    IPaymentRefundService refundService,
    ICatalogStock catalogStock,
    CustomOrderWaitRule waitRule,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<UpdateWorkshopOrderStatusCommand, Result<OrderDetailDto>>
{
    public async Task<Result<OrderDetailDto>> Handle(UpdateWorkshopOrderStatusCommand command, CancellationToken cancellationToken)
    {
        var order = await orderRepository.GetByIdAsync(command.OrderId, cancellationToken);
        if (order is null || order.PaidAt is null)
        {
            return Result.Failure<OrderDetailDto>(OrderingErrors.OrderNotFound);
        }

        var now = timeProvider.GetUtcNow();
        Result result;
        switch (Enum.Parse<OrderStatus>(command.Status!))
        {
            case OrderStatus.Preparing:
                result = order.StartPreparing(now);
                break;
            case OrderStatus.Shipped:
                var detail = OrderDetailOf(order);
                result = order.Ship(command.TrackingNo, await waitRule.IsWaitingAsync(detail, cancellationToken), now);
                break;
            case OrderStatus.Delivered:
                result = order.Deliver(now);
                break;
            case OrderStatus.Cancelled:
                result = await CancelProductsAsync(order, now, cancellationToken);
                break;
            default:
                result = Result.Failure(OrderingErrors.InvalidStatusTransition);
                break;
        }

        if (result.IsFailure)
        {
            return Result.Failure<OrderDetailDto>(result.Error);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        var updated = await orderReader.GetByIdAsync(order.Id, cancellationToken);
        return Result.Success(updated!);
    }

    /// <summary>Önce iade (hazır ürün kalemleri ve boşalan gönderimin kargosu), sonra iptal ve stok iadesi (BR-06).</summary>
    private async Task<Result> CancelProductsAsync(Order order, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (order.Status is not (OrderStatus.Paid or OrderStatus.Preparing) || !order.HasProductItems)
        {
            return Result.Failure(OrderingErrors.InvalidStatusTransition);
        }

        var productItems = order.Items.Where(i => i.Kind == OrderItemKind.Product).ToArray();
        var refunded = await refundService.GetRefundedItemRefsAsync(order.Id, cancellationToken);
        var itemIds = productItems.Where(i => !refunded.Contains(i.Id.ToString())).Select(i => i.Id).ToArray();
        var shippingRefs = ShipmentRefundPlanner.ShippingRefsToRefund(order, refunded, itemIds);

        var refund = await refundService.RefundItemsAsync(order.Id, itemIds, shippingRefs, cancellationToken);
        if (refund.IsFailure)
        {
            return Result.Failure(refund.Error);
        }

        await catalogStock.IncreaseAsync(
            productItems
                .Where(i => i.ProductVariantId.HasValue)
                .Select(i => new StockDecreaseItem(i.ProductVariantId!.Value, i.Quantity))
                .ToArray(),
            cancellationToken);

        return order.CancelProducts(refund.Value, now);
    }

    private static OrderDetailDto OrderDetailOf(Order order) =>
        new(
            order.Id,
            order.OrderNo,
            order.UserId,
            order.Status,
            order.ShippingMode,
            order.Items.Select(i => new OrderItemDto(i.Id, i.Kind, i.ProductVariantId, i.CustomOrderId, i.ProductName, i.Size, i.UnitPrice, i.Quantity, i.LineTotal)).ToArray(),
            order.Subtotal,
            order.ShippingFee,
            order.Total,
            order.ShippingAddress,
            order.TrackingNo,
            order.CreatedAt,
            order.PaidAt);
}

// ---------------------------------------------------------------------------------------------------------------
// Together otomatik kargosu (g7-03): özel sipariş kargoya verilince hazır ürün kısmı aynı takip numarasıyla Shipped olur.
// ---------------------------------------------------------------------------------------------------------------

internal sealed class ShipProductsWithCustomOrderHandler(
    IOrderRepository orderRepository,
    IPaymentRefundService refundService,
    IUnitOfWork unitOfWork,
    IAppLogger<ShipProductsWithCustomOrderHandler> logger) : IDomainEventHandler<CustomOrderStatusChanged>
{
    public async Task Handle(CustomOrderStatusChanged domainEvent, CancellationToken cancellationToken)
    {
        if (domainEvent.ToStatus != CustomOrderStatus.Shipped || string.IsNullOrWhiteSpace(domainEvent.TrackingNo))
        {
            return;
        }

        var orders = await orderRepository.ListPaidByCustomOrderIdAsync(domainEvent.CustomOrderId, cancellationToken);
        var changed = false;
        foreach (var order in orders.Where(o => o.ShippingMode == ShippingMode.Together
                                               && o.HasProductItems
                                               && o.Status is OrderStatus.Paid or OrderStatus.Preparing))
        {
            var item = order.Items.First(i => i.CustomOrderId == domainEvent.CustomOrderId);
            var refunded = await refundService.GetRefundedItemRefsAsync(order.Id, cancellationToken);
            if (refunded.Contains(item.Id.ToString()))
            {
                continue;
            }

            changed |= order.ShipWithCustomOrder(domainEvent.TrackingNo, domainEvent.OccurredAt).IsSuccess;
        }

        if (!changed)
        {
            return;
        }

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Hazır ürünler özel dikimle birlikte kargoya verilemedi. CustomOrderNo: {OrderNo}", domainEvent.OrderNo);
            throw;
        }
    }
}
