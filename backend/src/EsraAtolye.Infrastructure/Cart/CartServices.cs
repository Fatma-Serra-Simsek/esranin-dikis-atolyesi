using System.Security.Cryptography;
using EsraAtolye.Application.Cart;
using EsraAtolye.Infrastructure.Common.Persistence;
using Microsoft.EntityFrameworkCore;
using CartEntity = EsraAtolye.Domain.Cart.Cart;

namespace EsraAtolye.Infrastructure.Cart;

internal sealed class CartRepository(AppDbContext dbContext) : ICartRepository
{
    public async Task<CartEntity?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await dbContext.Set<CartEntity>()
            .FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);

    public async Task<CartEntity?> GetByGuestTokenAsync(string guestToken, CancellationToken cancellationToken = default) =>
        await dbContext.Set<CartEntity>()
            .FirstOrDefaultAsync(c => c.GuestToken == guestToken, cancellationToken);

    public void Add(CartEntity cart) => dbContext.Set<CartEntity>().Add(cart);

    public void Remove(CartEntity cart) => dbContext.Set<CartEntity>().Remove(cart);
}

internal sealed class CartStore(AppDbContext dbContext, TimeProvider timeProvider) : ICartReader, ICartWriter
{
    public async Task<IReadOnlyList<CartLineSnapshot>> GetUserCartLinesAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var cart = await dbContext.Set<CartEntity>()
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);

        if (cart is null)
        {
            return [];
        }

        return cart.Items
            .Select(i => new CartLineSnapshot(i.Id, i.Kind, i.ProductVariantId, i.CustomOrderId, i.Quantity))
            .ToList();
    }

    public async Task ClearUserCartAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var cart = await dbContext.Set<CartEntity>()
            .FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);

        cart?.Clear(timeProvider.GetUtcNow());
    }

    public async Task RemoveCustomOrderItemsAsync(
        Guid userId,
        IReadOnlyCollection<Guid> customOrderIds,
        CancellationToken cancellationToken = default)
    {
        var cart = await dbContext.Set<CartEntity>()
            .FirstOrDefaultAsync(c => c.UserId == userId, cancellationToken);

        cart?.RemoveUnavailableCustomOrderItems(customOrderIds.ToHashSet(), timeProvider.GetUtcNow());
    }
}

internal sealed class GuestTokenGenerator : IGuestTokenGenerator
{
    public string Generate()
    {
        Span<byte> bytes = stackalloc byte[32];
        RandomNumberGenerator.Fill(bytes);
        var encoded = Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
        return $"g_{encoded}";
    }
}
