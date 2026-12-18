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
}

public interface IGuestTokenGenerator
{
    string Generate();
}
