using CartEntity = EsraAtolye.Domain.Cart.Cart;

namespace EsraAtolye.Application.Cart;

public interface ICartRepository
{
    Task<CartEntity?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<CartEntity?> GetByGuestTokenAsync(string guestToken, CancellationToken cancellationToken = default);

    void Add(CartEntity cart);

    void Remove(CartEntity cart);
}
