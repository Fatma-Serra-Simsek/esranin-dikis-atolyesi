using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Paging;
using EsraAtolye.Domain.Common;
using EsraAtolye.Domain.Ordering;
using FluentValidation;

namespace EsraAtolye.Application.Ordering.Orders;

public sealed record ListOrdersQuery(Guid UserId, int Page, int PageSize)
    : IQuery<Result<PagedResult<OrderSummaryDto>>>;

internal sealed class ListOrdersQueryValidator : AbstractValidator<ListOrdersQuery>
{
    public ListOrdersQueryValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Page).MustBeValidPage();
        RuleFor(x => x.PageSize).MustBeValidPageSize();
    }
}

internal sealed class ListOrdersQueryHandler(IOrderQueries orderQueries)
    : IQueryHandler<ListOrdersQuery, Result<PagedResult<OrderSummaryDto>>>
{
    public async Task<Result<PagedResult<OrderSummaryDto>>> Handle(
        ListOrdersQuery query,
        CancellationToken cancellationToken)
    {
        var result = await orderQueries.ListPaidForUserAsync(query.UserId, query.Page, query.PageSize, cancellationToken);
        return Result.Success(result);
    }
}

public sealed record GetOrderQuery(Guid UserId, Guid OrderId) : IQuery<Result<OrderDetailDto>>;

internal sealed class GetOrderQueryHandler(IOrderQueries orderQueries)
    : IQueryHandler<GetOrderQuery, Result<OrderDetailDto>>
{
    public async Task<Result<OrderDetailDto>> Handle(GetOrderQuery query, CancellationToken cancellationToken)
    {
        var order = await orderQueries.GetDetailForUserAsync(query.OrderId, query.UserId, cancellationToken);
        return order is null
            ? Result.Failure<OrderDetailDto>(OrderingErrors.OrderNotFound)
            : Result.Success(order);
    }
}
