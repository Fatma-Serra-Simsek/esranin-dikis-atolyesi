namespace EsraAtolye.Application.Ordering.Addresses;

/// <summary>Kullanıcının adresinin siparişe kopyalanacak hali.</summary>
public sealed record AddressSnapshot(string FullName, string Phone, string City, string District, string AddressLine);

/// <summary>
/// Tailoring'in kullanıcı adresini Ordering'in tablosuna dokunmadan okuması için arayüz (ADR-012).
/// Uygulaması Infrastructure/Ordering'dedir.
/// </summary>
public interface IAddressLookup
{
    /// <summary>Adres yoksa ya da kullanıcının değilse null döner.</summary>
    Task<AddressSnapshot?> GetForUserAsync(Guid addressId, Guid userId, CancellationToken cancellationToken = default);
}
