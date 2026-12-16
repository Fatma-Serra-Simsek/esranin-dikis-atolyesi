using System.Globalization;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Paging;
using EsraAtolye.Domain.Common;
using FluentValidation;

namespace EsraAtolye.Application.Catalog;

public static class ProductSortOptions
{
    public const string Newest = "newest";
    public const string PriceAsc = "priceAsc";
    public const string PriceDesc = "priceDesc";
    public const string NameAsc = "nameAsc";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Newest,
        PriceAsc,
        PriceDesc,
        NameAsc
    };
}

public sealed record ListProductsQuery(
    string? Category = null,
    string? Size = null,
    decimal? MinPrice = null,
    decimal? MaxPrice = null,
    string? Sort = null,
    int Page = PagingRules.DefaultPage,
    int PageSize = PagingRules.DefaultPageSize) : IQuery<Result<PagedResult<ProductSummaryDto>>>;

public sealed class ListProductsQueryValidator : AbstractValidator<ListProductsQuery>
{
    public ListProductsQueryValidator()
    {
        RuleFor(x => x.Page).MustBeValidPage();
        RuleFor(x => x.PageSize).MustBeValidPageSize();

        RuleFor(x => x.MinPrice)
            .GreaterThanOrEqualTo(0)
            .When(x => x.MinPrice.HasValue)
            .WithMessage("En düşük fiyat negatif olamaz.");

        RuleFor(x => x.MaxPrice)
            .GreaterThanOrEqualTo(0)
            .When(x => x.MaxPrice.HasValue)
            .WithMessage("En yüksek fiyat negatif olamaz.");

        RuleFor(x => x.MinPrice)
            .LessThanOrEqualTo(x => x.MaxPrice!.Value)
            .When(x => x.MinPrice.HasValue && x.MaxPrice.HasValue)
            .WithMessage("En düşük fiyat, en yüksek fiyattan büyük olamaz.");

        RuleFor(x => x.Sort)
            .Must(sort => sort is null || ProductSortOptions.All.Contains(sort))
            .WithMessage("Geçersiz sıralama değeri. Kullanılabilir değerler: newest, priceAsc, priceDesc, nameAsc.");
    }
}

internal sealed class ListProductsQueryHandler(IProductQueries productQueries, ICatalogCache catalogCache)
    : IQueryHandler<ListProductsQuery, Result<PagedResult<ProductSummaryDto>>>
{
    public Task<Result<PagedResult<ProductSummaryDto>>> Handle(
        ListProductsQuery query,
        CancellationToken cancellationToken)
    {
        var sort = string.IsNullOrEmpty(query.Sort) ? ProductSortOptions.Newest : query.Sort;
        var filter = new ListProductsFilter(
            query.Category,
            query.Size,
            query.MinPrice,
            query.MaxPrice,
            sort,
            query.Page,
            query.PageSize);

        var key = BuildCacheKey(filter);
        return catalogCache.GetOrCreateAsync(
            key,
            CatalogCacheArea.Products,
            async () => Result.Success(await productQueries.ListProductsAsync(filter, cancellationToken)),
            cancellationToken);
    }

    private static string BuildCacheKey(ListProductsFilter filter) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"catalog:products:list:c={filter.Category?.Trim().ToLowerInvariant() ?? ""}|s={filter.Size?.Trim().ToUpperInvariant() ?? ""}|min={filter.MinPrice}|max={filter.MaxPrice}|sort={filter.Sort}|p={filter.Page}|ps={filter.PageSize}");
}
