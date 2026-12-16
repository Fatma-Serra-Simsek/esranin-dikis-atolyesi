namespace EsraAtolye.Application.Common.Paging;

/// <summary>Sözleşmedeki PagedResult ile aynı alanlar: items, page, pageSize, totalCount.</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
