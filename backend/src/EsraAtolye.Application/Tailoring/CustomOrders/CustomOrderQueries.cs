using EsraAtolye.Application.Catalog;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Paging;
using EsraAtolye.Domain.Common;
using EsraAtolye.Domain.Tailoring;
using FluentValidation;

namespace EsraAtolye.Application.Tailoring.CustomOrders;

/// <summary>Kullanıcının özel siparişleri (listCustomOrders); en yeni üstte, ortak sayfa kuralıyla.</summary>
public sealed record ListCustomOrdersQuery(Guid UserId, int Page, int PageSize)
    : IQuery<Result<PagedResult<CustomOrderSummaryDto>>>;

internal sealed class ListCustomOrdersQueryValidator : AbstractValidator<ListCustomOrdersQuery>
{
    public ListCustomOrdersQueryValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Page).MustBeValidPage();
        RuleFor(x => x.PageSize).MustBeValidPageSize();
    }
}

internal sealed class ListCustomOrdersQueryHandler(ICustomOrderQueries queries, IFabricLookup fabricLookup)
    : IQueryHandler<ListCustomOrdersQuery, Result<PagedResult<CustomOrderSummaryDto>>>
{
    public async Task<Result<PagedResult<CustomOrderSummaryDto>>> Handle(
        ListCustomOrdersQuery query,
        CancellationToken cancellationToken)
    {
        var page = await queries.ListForUserAsync(query.UserId, query.Page, query.PageSize, cancellationToken);
        var fabrics = await fabricLookup.GetByIdsAsync(
            page.Items.Select(i => i.FabricId).Distinct().ToArray(),
            cancellationToken);

        var items = page.Items
            .Select(row => new CustomOrderSummaryDto(
                row.Id,
                row.OrderNo,
                row.Status,
                row.TemplateName,
                fabrics.TryGetValue(row.FabricId, out var fabric) ? fabric.Name : string.Empty,
                row.LatestQuotePrice,
                row.CreatedAt))
            .ToArray();

        return Result.Success(new PagedResult<CustomOrderSummaryDto>(items, page.Page, page.PageSize, page.TotalCount));
    }
}

/// <summary>Kullanıcının özel siparişi (getCustomOrder); başkasının ya da olmayan sipariş 404.</summary>
public sealed record GetCustomOrderQuery(Guid UserId, Guid OrderId) : IQuery<Result<CustomOrderDetailDto>>;

internal sealed class GetCustomOrderQueryHandler(
    ICustomOrderQueries queries,
    IFabricLookup fabricLookup,
    EsraAtolye.Application.Ordering.Orders.IOrderReader orderReader)
    : IQueryHandler<GetCustomOrderQuery, Result<CustomOrderDetailDto>>
{
    public async Task<Result<CustomOrderDetailDto>> Handle(GetCustomOrderQuery query, CancellationToken cancellationToken)
    {
        var data = await queries.GetDetailForUserAsync(query.OrderId, query.UserId, cancellationToken);
        if (data is null)
        {
            return Result.Failure<CustomOrderDetailDto>(TailoringErrors.CustomOrderNotFound);
        }

        var fabric = await fabricLookup.GetAsync(data.Design.FabricId, cancellationToken);
        var detail = CustomOrderMapper.ToDetail(data.Order, data.Design, data.Template, fabric?.Name ?? string.Empty);
        return Result.Success(await PaidOrderRef.AttachAsync(detail, orderReader, cancellationToken));
    }
}
