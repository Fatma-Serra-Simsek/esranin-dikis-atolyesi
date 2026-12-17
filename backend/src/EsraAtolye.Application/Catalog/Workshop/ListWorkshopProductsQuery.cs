using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Paging;
using EsraAtolye.Domain.Common;
using FluentValidation;

namespace EsraAtolye.Application.Catalog.Workshop;

public sealed record ListWorkshopProductsQuery(
    string? Search,
    bool? IsActive,
    int Page = PagingRules.DefaultPage,
    int PageSize = PagingRules.DefaultPageSize) : IQuery<Result<PagedResult<WorkshopProductDto>>>;

public sealed class ListWorkshopProductsQueryValidator : AbstractValidator<ListWorkshopProductsQuery>
{
    public ListWorkshopProductsQueryValidator()
    {
        RuleFor(q => q.Page).MustBeValidPage();
        RuleFor(q => q.PageSize).MustBeValidPageSize();
    }
}

internal sealed class ListWorkshopProductsQueryHandler(
    IProductQueries queries) : IQueryHandler<ListWorkshopProductsQuery, Result<PagedResult<WorkshopProductDto>>>
{
    public async Task<Result<PagedResult<WorkshopProductDto>>> Handle(
        ListWorkshopProductsQuery query,
        CancellationToken cancellationToken)
    {
        var filter = new ListWorkshopProductsFilter(
            query.Search,
            query.IsActive,
            query.Page,
            query.PageSize);

        var page = await queries.ListWorkshopProductsAsync(filter, cancellationToken);
        return Result.Success(page);
    }
}
