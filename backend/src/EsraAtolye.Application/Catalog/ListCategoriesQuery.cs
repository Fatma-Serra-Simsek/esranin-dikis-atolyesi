using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Domain.Common;

namespace EsraAtolye.Application.Catalog;

public sealed record ListCategoriesQuery : IQuery<Result<IReadOnlyList<CategoryDto>>>;

internal sealed class ListCategoriesQueryHandler(IProductQueries productQueries)
    : IQueryHandler<ListCategoriesQuery, Result<IReadOnlyList<CategoryDto>>>
{
    public async Task<Result<IReadOnlyList<CategoryDto>>> Handle(
        ListCategoriesQuery query,
        CancellationToken cancellationToken)
    {
        var categories = await productQueries.ListCategoriesAsync(cancellationToken);
        return Result.Success(categories);
    }
}
