using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Tailoring;

/// <summary>
/// Özel siparişin teslimat adresi; kullanıcının adresinin kopyası (snapshot). Teklif talebinde alınmaz;
/// g7-02'de ödeme anında siparişin teslimat adresinden kopyalanır (20 Aralık kararı).
/// </summary>
public sealed record ShippingAddress(
    string FullName,
    string Phone,
    string City,
    string District,
    string AddressLine)
{
    public static ShippingAddress Create(
        string fullName,
        string phone,
        string city,
        string district,
        string addressLine)
    {
        Guard.AgainstNullOrEmpty(fullName);
        Guard.AgainstNullOrEmpty(phone);
        Guard.AgainstNullOrEmpty(city);
        Guard.AgainstNullOrEmpty(district);
        Guard.AgainstNullOrEmpty(addressLine);

        return new ShippingAddress(fullName.Trim(), phone.Trim(), city.Trim(), district.Trim(), addressLine.Trim());
    }
}
