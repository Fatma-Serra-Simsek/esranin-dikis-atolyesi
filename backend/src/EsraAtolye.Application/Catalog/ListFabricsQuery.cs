using System.Globalization;
using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Common.Paging;
using EsraAtolye.Domain.Common;
using FluentValidation;

namespace EsraAtolye.Application.Catalog;

public sealed record ListFabricsQuery(
    string? Type = null,
    string? Color = null,
    string? Composition = null,
    decimal? MinPrice = null,
    decimal? MaxPrice = null,
    int Page = PagingRules.DefaultPage,
    int PageSize = PagingRules.DefaultPageSize) : IQuery<Result<PagedResult<FabricSummaryDto>>>;

public sealed class ListFabricsQueryValidator : AbstractValidator<ListFabricsQuery>
{
    public ListFabricsQueryValidator()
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
    }
}

internal sealed class ListFabricsQueryHandler(IFabricQueries fabricQueries, ICatalogCache catalogCache)
    : IQueryHandler<ListFabricsQuery, Result<PagedResult<FabricSummaryDto>>>
{
    public Task<Result<PagedResult<FabricSummaryDto>>> Handle(
        ListFabricsQuery query,
        CancellationToken cancellationToken)
    {
        var filter = new ListFabricsFilter(
            query.Type,
            query.Color,
            query.Composition,
            query.MinPrice,
            query.MaxPrice,
            query.Page,
            query.PageSize);

        var key = BuildCacheKey(filter);
        return catalogCache.GetOrCreateAsync(
            key,
            CatalogCacheArea.Fabrics,
            async () => Result.Success(await fabricQueries.ListFabricsAsync(filter, cancellationToken)),
            cancellationToken);
    }

    private static readonly CultureInfo TurkishCulture = CultureInfo.GetCultureInfo("tr-TR");

    private static string BuildCacheKey(ListFabricsFilter filter) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"catalog:fabrics:list:t={filter.Type?.Trim().ToLower(TurkishCulture) ?? ""}|c={filter.Color?.Trim().ToLower(TurkishCulture) ?? ""}|comp={filter.Composition?.Trim().ToLower(TurkishCulture) ?? ""}|min={filter.MinPrice}|max={filter.MaxPrice}|p={filter.Page}|ps={filter.PageSize}");
}
