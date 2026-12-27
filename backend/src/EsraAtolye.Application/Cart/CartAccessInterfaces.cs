namespace EsraAtolye.Application.Cart;

public interface ICartReader
{
    Task<IReadOnlyList<CartLineSnapshot>> GetUserCartLinesAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}

public interface ICartWriter
{
    Task ClearUserCartAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Checkout'ta artık satın alınamayan özel dikim satırlarını sepetten düşürür (g7-02).</summary>
    Task RemoveCustomOrderItemsAsync(
        Guid userId,
        IReadOnlyCollection<Guid> customOrderIds,
        CancellationToken cancellationToken = default);
}

public interface IGuestTokenGenerator
{
    string Generate();
}
