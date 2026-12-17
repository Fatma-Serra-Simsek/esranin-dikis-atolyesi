using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Paging;
using EsraAtolye.Domain.Common;
using FluentValidation;

namespace EsraAtolye.Application.Catalog.Workshop;

public sealed record ListWorkshopFabricsQuery(
    string? Search,
    bool? IsActive,
    int Page = PagingRules.DefaultPage,
    int PageSize = PagingRules.DefaultPageSize) : IQuery<Result<PagedResult<WorkshopFabricDto>>>;

public sealed class ListWorkshopFabricsQueryValidator : AbstractValidator<ListWorkshopFabricsQuery>
{
    public ListWorkshopFabricsQueryValidator()
    {
        RuleFor(q => q.Page).MustBeValidPage();
        RuleFor(q => q.PageSize).MustBeValidPageSize();
    }
}

internal sealed class ListWorkshopFabricsQueryHandler(
    IFabricQueries queries) : IQueryHandler<ListWorkshopFabricsQuery, Result<PagedResult<WorkshopFabricDto>>>
{
    public async Task<Result<PagedResult<WorkshopFabricDto>>> Handle(
        ListWorkshopFabricsQuery query,
        CancellationToken cancellationToken)
    {
        var filter = new ListWorkshopFabricsFilter(
            query.Search,
            query.IsActive,
            query.Page,
            query.PageSize);

        var page = await queries.ListWorkshopFabricsAsync(filter, cancellationToken);
        return Result.Success(page);
    }
}
