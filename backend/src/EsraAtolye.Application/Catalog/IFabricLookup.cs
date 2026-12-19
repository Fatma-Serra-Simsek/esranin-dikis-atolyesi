namespace EsraAtolye.Application.Catalog;

/// <summary>Kumaşın modüller arası görünümü: adı, ilk görseli, satışta mı ve stokta mı.</summary>
public sealed record FabricSnapshot(Guid Id, string Name, string? ImageUrl, bool IsActive, bool IsInStock);

/// <summary>
/// Tailoring'in kumaş bilgisini Catalog'un tablosuna dokunmadan okuması için arayüz (ADR-012).
/// Uygulaması Infrastructure/Catalog'dadır.
/// </summary>
public interface IFabricLookup
{
    Task<FabricSnapshot?> GetAsync(Guid fabricId, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, FabricSnapshot>> GetByIdsAsync(
        IReadOnlyCollection<Guid> fabricIds,
        CancellationToken cancellationToken = default);
}
