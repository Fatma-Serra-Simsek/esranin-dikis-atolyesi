using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Ordering;

public sealed record ShippingAddress(
    string FullName,
    string Phone,
    string City,
    string District,
    string AddressLine)
{
    public static ShippingAddress FromAddress(Address address)
    {
        ArgumentNullException.ThrowIfNull(address);
        return Create(address.FullName, address.Phone, address.City, address.District, address.AddressLine);
    }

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

        return new ShippingAddress(
            fullName.Trim(),
            phone.Trim(),
            city.Trim(),
            district.Trim(),
            addressLine.Trim());
    }
}
