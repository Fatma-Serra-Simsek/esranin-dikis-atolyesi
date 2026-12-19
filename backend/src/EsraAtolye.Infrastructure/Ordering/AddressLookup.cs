using EsraAtolye.Application.Ordering.Addresses;
using EsraAtolye.Domain.Ordering;
using EsraAtolye.Infrastructure.Common.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EsraAtolye.Infrastructure.Ordering;

/// <summary>IAddressLookup'ın Ordering tarafındaki uygulaması; Tailoring adres tablosuna dokunmaz.</summary>
internal sealed class AddressLookup(AppDbContext dbContext) : IAddressLookup
{
    public async Task<AddressSnapshot?> GetForUserAsync(
        Guid addressId,
        Guid userId,
        CancellationToken cancellationToken = default) =>
        await dbContext.Set<Address>()
            .AsNoTracking()
            .Where(a => a.Id == addressId && a.UserId == userId)
            .Select(a => new AddressSnapshot(a.FullName, a.Phone, a.City, a.District, a.AddressLine))
            .FirstOrDefaultAsync(cancellationToken);
}
