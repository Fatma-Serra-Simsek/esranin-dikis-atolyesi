using EsraAtolye.Domain.Ordering;

namespace EsraAtolye.Application.Ordering.Addresses;

public sealed record AddressDto(
    Guid Id,
    string Title,
    string FullName,
    string Phone,
    string City,
    string District,
    string AddressLine,
    bool IsDefault)
{
    public static AddressDto FromEntity(Address address) =>
        new(
            address.Id,
            address.Title,
            address.FullName,
            address.Phone,
            address.City,
            address.District,
            address.AddressLine,
            address.IsDefault);
}

public interface IAddressRepository
{
    Task<IReadOnlyList<Address>> ListByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<Address?> GetByIdForUserAsync(Guid id, Guid userId, CancellationToken cancellationToken = default);

    void Add(Address address);

    void Remove(Address address);
}
