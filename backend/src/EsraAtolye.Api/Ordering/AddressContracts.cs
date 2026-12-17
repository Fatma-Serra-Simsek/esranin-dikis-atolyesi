using EsraAtolye.Application.Ordering.Addresses;

namespace EsraAtolye.Api.Ordering;

public sealed record AddressRequest(
    string Title,
    string FullName,
    string Phone,
    string City,
    string District,
    string AddressLine,
    bool IsDefault);

public sealed record AddressResponse(
    Guid Id,
    string Title,
    string FullName,
    string Phone,
    string City,
    string District,
    string AddressLine,
    bool IsDefault)
{
    public static AddressResponse FromDto(AddressDto dto) =>
        new(dto.Id, dto.Title, dto.FullName, dto.Phone, dto.City, dto.District, dto.AddressLine, dto.IsDefault);
}
