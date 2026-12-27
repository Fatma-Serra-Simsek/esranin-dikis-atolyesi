using EsraAtolye.Application.Common.Persistence;
using EsraAtolye.Domain.Common;
using EsraAtolye.Domain.Tailoring;

namespace EsraAtolye.Application.Tailoring.CustomOrders;

/// <summary>Sepet ve ödeme için özel siparişin özeti (g7-02). DisplayName: "Özel dikim: Elbise (OZ-…)".</summary>
public sealed record CustomOrderCartInfoDto(
    Guid Id,
    string OrderNo,
    Guid UserId,
    CustomOrderStatus Status,
    decimal? LatestQuotePrice,
    int? LatestQuoteDeliveryDays,
    string TemplateName,
    string? TrackingNo)
{
    public string DisplayName => $"Özel dikim: {TemplateName} ({OrderNo})";

    public bool IsPurchasableBy(Guid userId) =>
        UserId == userId && Status == CustomOrderStatus.Approved && LatestQuotePrice is > 0m;
}

/// <summary>
/// Cart ve Ordering'in özel siparişi Tailoring'in tablolarına dokunmadan okuması için arayüz (ADR-012; g7-02).
/// </summary>
public interface ICustomOrderCartInfo
{
    Task<IReadOnlyDictionary<Guid, CustomOrderCartInfoDto>> GetAsync(
        IReadOnlyCollection<Guid> customOrderIds,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Ödeme başarılı olunca Ordering'in özel siparişi Paid yapması için arayüz (g7-02). Değişiklik çağıranın
/// SaveChanges'ıyla aynı kayıtta yazılır. Özel sipariş artık Approved değilse başarısız döner; çağıran o kalemi iade eder.
/// </summary>
public interface ICustomOrderPayment
{
    Task<Result> MarkPaidAsync(
        Guid customOrderId,
        Guid orderId,
        Guid paidBy,
        PaidShippingAddress shippingAddress,
        DateTimeOffset now,
        CancellationToken cancellationToken = default);
}

/// <summary>Siparişin teslimat adresi; özel siparişe kopyalanır.</summary>
public sealed record PaidShippingAddress(string FullName, string Phone, string City, string District, string AddressLine);

internal sealed class CustomOrderCartInfo(ICustomOrderQueries queries) : ICustomOrderCartInfo
{
    public Task<IReadOnlyDictionary<Guid, CustomOrderCartInfoDto>> GetAsync(
        IReadOnlyCollection<Guid> customOrderIds,
        CancellationToken cancellationToken = default) =>
        customOrderIds.Count == 0
            ? Task.FromResult<IReadOnlyDictionary<Guid, CustomOrderCartInfoDto>>(new Dictionary<Guid, CustomOrderCartInfoDto>())
            : queries.GetCartInfoAsync(customOrderIds, cancellationToken);
}

internal sealed class CustomOrderPayment(ICustomOrderRepository repository) : ICustomOrderPayment
{
    public async Task<Result> MarkPaidAsync(
        Guid customOrderId,
        Guid orderId,
        Guid paidBy,
        PaidShippingAddress shippingAddress,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        var order = await repository.GetByIdAsync(customOrderId, cancellationToken);
        if (order is null)
        {
            return Result.Failure(TailoringErrors.CustomOrderNotFound);
        }

        // Ödemeyi yapan müşteri siparişin sahibi olmalıdır (checkout'ta da denetlenir).
        return order.UserId != paidBy
            ? Result.Failure(TailoringErrors.CustomOrderNotFound)
            : order.MarkPaid(
                ShippingAddress.Create(
                    shippingAddress.FullName,
                    shippingAddress.Phone,
                    shippingAddress.City,
                    shippingAddress.District,
                    shippingAddress.AddressLine),
                paidBy,
                now);
    }
}
