namespace EsraAtolye.Application.Ordering.Shipping;

/// <summary>
/// Kargo ücreti ve ücretsiz kargo eşiği. G7'de (g7-04) uygulaması yapılandırmadan veritabanına (ordering.shipping_settings)
/// geçti; çağıranlar değişmedi.
/// </summary>
public interface IShippingSettings
{
    decimal Fee { get; }

    decimal FreeThreshold { get; }

    /// <summary>Eşik boş bırakıldıysa ücretsiz kargo kapalıdır; her gönderimde ücret alınır.</summary>
    bool IsFreeShippingEnabled => true;
}
