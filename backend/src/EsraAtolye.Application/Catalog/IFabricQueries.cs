using EsraAtolye.Application.Common.Paging;

namespace EsraAtolye.Application.Catalog;

public sealed record ListFabricsFilter(
    string? Type,
    string? Color,
    string? Composition,
    decimal? MinPrice,
    decimal? MaxPrice,
    int Page,
    int PageSize);

public sealed record ListWorkshopFabricsFilter(
    string? Search,
    bool? IsActive,
    int Page,
    int PageSize);

public interface IFabricQueries
{
    Task<PagedResult<FabricSummaryDto>> ListFabricsAsync(
        ListFabricsFilter filter,
        CancellationToken cancellationToken = default);

    Task<FabricDetailDto?> GetFabricAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PagedResult<WorkshopFabricDto>> ListWorkshopFabricsAsync(
        ListWorkshopFabricsFilter filter,
        CancellationToken cancellationToken = default);
}
