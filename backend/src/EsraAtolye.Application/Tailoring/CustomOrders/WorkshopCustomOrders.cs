using EsraAtolye.Application.Catalog;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Paging;
using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Application.Identity;
using EsraAtolye.Domain.Common;
using EsraAtolye.Domain.Tailoring;
using FluentValidation;

namespace EsraAtolye.Application.Tailoring.CustomOrders;

/// <summary>Teklif geçerlilik süresi (gün). G9'da site ayarlarına taşınana kadar Tailoring:QuoteValidityDays'ten okunur.</summary>
public interface IQuoteSettings
{
    int ValidityDays { get; }
}

public sealed record WorkshopCustomerDto(Guid Id, string FullName, string Email, string? Phone);

public sealed record WorkshopCustomOrderSummaryDto(
    Guid Id,
    string OrderNo,
    CustomOrderStatus Status,
    string TemplateName,
    string FabricName,
    decimal? LatestQuotePrice,
    DateTimeOffset CreatedAt,
    string CustomerName,
    string? TrackingNo);

public sealed record WorkshopCustomOrderDetailDto(CustomOrderDetailDto Order, WorkshopCustomerDto Customer);

internal static class WorkshopCustomOrderRules
{
    public const decimal MaxQuotePrice = 1_000_000m;
    public const int MinTrackingNoLength = 3;
    public const int MaxTrackingNoLength = 40;

    public static bool HasAtMostTwoDecimals(decimal value) => decimal.Round(value, 2) == value;

    /// <summary>
    /// Müşteri bilgisi Identity'den okunur. Telefon kullanıcıda yoksa ve sipariş ödendiyse teslimat adresindeki telefon
    /// kullanılır; ödemeden önce yalnızca kullanıcıdaki bilgiler gösterilir (20 Aralık kararı).
    /// </summary>
    public static WorkshopCustomerDto ToCustomer(Guid userId, UserContactDto? contact, ShippingAddress? shippingAddress) =>
        new(
            userId,
            contact?.FullName ?? string.Empty,
            contact?.Email ?? string.Empty,
            !string.IsNullOrWhiteSpace(contact?.Phone) ? contact.Phone : shippingAddress?.Phone);
}

// ---------------------------------------------------------------------------------------------------------------
// listWorkshopQuoteRequests (g7-01)
// ---------------------------------------------------------------------------------------------------------------

public sealed record ListWorkshopQuoteRequestsQuery(IReadOnlyList<string>? Statuses, int Page, int PageSize)
    : IQuery<Result<PagedResult<WorkshopCustomOrderSummaryDto>>>;

internal sealed class ListWorkshopQuoteRequestsQueryValidator : AbstractValidator<ListWorkshopQuoteRequestsQuery>
{
    public ListWorkshopQuoteRequestsQueryValidator()
    {
        RuleFor(x => x.Page).MustBeValidPage();
        RuleFor(x => x.PageSize).MustBeValidPageSize();
        RuleForEach(x => x.Statuses)
            .Must(s => Enum.TryParse<CustomOrderStatus>(s, ignoreCase: false, out _))
            .WithMessage("Geçersiz durum filtresi.")
            .OverridePropertyName("status");
    }
}

internal sealed class ListWorkshopQuoteRequestsQueryHandler(
    ICustomOrderQueries queries,
    IFabricLookup fabricLookup,
    IUserContactLookup userContactLookup)
    : IQueryHandler<ListWorkshopQuoteRequestsQuery, Result<PagedResult<WorkshopCustomOrderSummaryDto>>>
{
    public async Task<Result<PagedResult<WorkshopCustomOrderSummaryDto>>> Handle(
        ListWorkshopQuoteRequestsQuery query,
        CancellationToken cancellationToken)
    {
        var statuses = (query.Statuses ?? [])
            .Select(s => Enum.Parse<CustomOrderStatus>(s))
            .Distinct()
            .ToArray();

        var page = await queries.ListForWorkshopAsync(statuses, query.Page, query.PageSize, cancellationToken);
        var fabrics = await fabricLookup.GetByIdsAsync(page.Items.Select(i => i.FabricId).Distinct().ToArray(), cancellationToken);
        var customers = await userContactLookup.GetByIdsAsync(page.Items.Select(i => i.UserId).Distinct().ToArray(), cancellationToken);

        var items = page.Items
            .Select(row => new WorkshopCustomOrderSummaryDto(
                row.Id,
                row.OrderNo,
                row.Status,
                row.TemplateName,
                fabrics.TryGetValue(row.FabricId, out var fabric) ? fabric.Name : string.Empty,
                row.LatestQuotePrice,
                row.CreatedAt,
                customers.TryGetValue(row.UserId, out var customer) ? customer.FullName : string.Empty,
                row.TrackingNo))
            .ToArray();

        return Result.Success(new PagedResult<WorkshopCustomOrderSummaryDto>(items, page.Page, page.PageSize, page.TotalCount));
    }
}

// ---------------------------------------------------------------------------------------------------------------
// getWorkshopCustomOrder (g7-01)
// ---------------------------------------------------------------------------------------------------------------

public sealed record GetWorkshopCustomOrderQuery(Guid OrderId) : IQuery<Result<WorkshopCustomOrderDetailDto>>;

internal sealed class GetWorkshopCustomOrderQueryHandler(
    ICustomOrderQueries queries,
    IFabricLookup fabricLookup,
    IUserContactLookup userContactLookup,
    EsraAtolye.Application.Ordering.Orders.IOrderReader orderReader)
    : IQueryHandler<GetWorkshopCustomOrderQuery, Result<WorkshopCustomOrderDetailDto>>
{
    public Task<Result<WorkshopCustomOrderDetailDto>> Handle(GetWorkshopCustomOrderQuery query, CancellationToken cancellationToken) =>
        WorkshopCustomOrderDetailLoader.LoadAsync(queries, fabricLookup, userContactLookup, orderReader, query.OrderId, cancellationToken);
}

internal static class WorkshopCustomOrderDetailLoader
{
    public static async Task<Result<WorkshopCustomOrderDetailDto>> LoadAsync(
        ICustomOrderQueries queries,
        IFabricLookup fabricLookup,
        IUserContactLookup userContactLookup,
        EsraAtolye.Application.Ordering.Orders.IOrderReader orderReader,
        Guid orderId,
        CancellationToken cancellationToken)
    {
        var data = await queries.GetDetailAsync(orderId, cancellationToken);
        if (data is null)
        {
            return Result.Failure<WorkshopCustomOrderDetailDto>(TailoringErrors.CustomOrderNotFound);
        }

        var fabric = await fabricLookup.GetAsync(data.Design.FabricId, cancellationToken);
        var contact = await userContactLookup.GetByIdAsync(data.Order.UserId, cancellationToken);
        var detail = await PaidOrderRef.AttachAsync(
            CustomOrderMapper.ToDetail(data.Order, data.Design, data.Template, fabric?.Name ?? string.Empty),
            orderReader,
            cancellationToken);

        return Result.Success(new WorkshopCustomOrderDetailDto(
            detail,
            WorkshopCustomOrderRules.ToCustomer(data.Order.UserId, contact, data.Order.ShippingAddress)));
    }
}

// ---------------------------------------------------------------------------------------------------------------
// createWorkshopQuote (g7-01): fiyat yalnızca ürünün fiyatıdır; kargo sepette eklenir (17 Aralık kararı).
// ---------------------------------------------------------------------------------------------------------------

public sealed record CreateWorkshopQuoteCommand(
    Guid OrderId,
    Guid ChangedBy,
    decimal Price,
    int DeliveryDays,
    string? Note) : ICommand<Result<QuoteDto>>;

internal sealed class CreateWorkshopQuoteCommandValidator : AbstractValidator<CreateWorkshopQuoteCommand>
{
    public CreateWorkshopQuoteCommandValidator()
    {
        RuleFor(x => x.ChangedBy).NotEmpty();
        RuleFor(x => x.Price)
            .GreaterThan(0m).WithMessage("Fiyat 0'dan büyük olmalı.")
            .LessThanOrEqualTo(WorkshopCustomOrderRules.MaxQuotePrice).WithMessage("Fiyat en fazla 1.000.000 TL olabilir.")
            .Must(WorkshopCustomOrderRules.HasAtMostTwoDecimals).WithMessage("Fiyat en fazla iki ondalık basamak içerebilir.");
        RuleFor(x => x.DeliveryDays)
            .InclusiveBetween(Quote.MinDeliveryDays, Quote.MaxDeliveryDays)
            .WithMessage("Teslim süresi 1 ile 120 gün arasında olmalı.");
        RuleFor(x => x.Note)
            .MaximumLength(Quote.MaxNoteLength)
            .WithMessage("Not en fazla 1000 karakter olabilir.");
    }
}

internal sealed class CreateWorkshopQuoteCommandHandler(
    ICustomOrderRepository repository,
    IQuoteSettings quoteSettings,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<CreateWorkshopQuoteCommand, Result<QuoteDto>>
{
    public async Task<Result<QuoteDto>> Handle(CreateWorkshopQuoteCommand command, CancellationToken cancellationToken)
    {
        var order = await repository.GetByIdAsync(command.OrderId, cancellationToken);
        if (order is null)
        {
            return Result.Failure<QuoteDto>(TailoringErrors.CustomOrderNotFound);
        }

        var now = timeProvider.GetUtcNow();
        var validUntil = now.AddDays(quoteSettings.ValidityDays);
        var quote = order.ProvideQuote(command.Price, command.DeliveryDays, command.Note, validUntil, command.ChangedBy, now);
        if (quote.IsFailure)
        {
            return Result.Failure<QuoteDto>(quote.Error);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var q = quote.Value;
        return Result.Success(new QuoteDto(q.Id, q.Price, q.DeliveryDays, q.Note, q.ValidUntil, q.CreatedAt));
    }
}
