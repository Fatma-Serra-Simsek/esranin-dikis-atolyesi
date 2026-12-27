namespace EsraAtolye.Application.Tailoring.CustomOrders;

/// <summary>Panel özeti için özel sipariş sayıları (g7-11).</summary>
/// <param name="AwaitingQuote">AwaitingQuote durumundaki özel siparişler (bekleyen teklif).</param>
/// <param name="InProduction">Paid, Cutting ya da Sewing durumundaki özel siparişler (hazırlanacak).</param>
public sealed record CustomOrderCountsDto(int AwaitingQuote, int InProduction);

/// <summary>
/// Tailoring'in panel özetine verdiği sayılar (g7-11). Ordering'deki özet sorgusu Tailoring'in tablolarına
/// doğrudan gitmez; bu arayüzü kullanır.
/// </summary>
public interface ICustomOrderCounts
{
    Task<CustomOrderCountsDto> GetWorkshopCountsAsync(CancellationToken cancellationToken = default);
}
