using EsraAtolye.Application.Ordering.Addresses;
using EsraAtolye.Domain.Ordering;
using EsraAtolye.Infrastructure.Common.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EsraAtolye.Infrastructure.Ordering;

internal sealed class AddressRepository(AppDbContext dbContext) : IAddressRepository
{
    public async Task<IReadOnlyList<Address>> ListByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default) =>
        await dbContext.Set<Address>()
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.IsDefault)
            .ThenBy(a => a.Title)
            .ToListAsync(cancellationToken);

    public async Task<Address?> GetByIdForUserAsync(
        Guid id,
        Guid userId,
        CancellationToken cancellationToken = default) =>
        await dbContext.Set<Address>()
            .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId, cancellationToken);

    public void Add(Address address) => dbContext.Set<Address>().Add(address);

    public void Remove(Address address) => dbContext.Set<Address>().Remove(address);
}
