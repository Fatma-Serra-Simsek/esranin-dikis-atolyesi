using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Ordering;

/// <summary>
/// Kargo ücreti ve ücretsiz kargo eşiği (ordering.shipping_settings; tek satır, g7-04). Eşik boşsa ücretsiz kargo kapalıdır.
/// Esra (Workshop) ve Admin panelden değiştirir; değişiklik yalnızca yeni sepet hesaplarına ve yeni siparişlere uygulanır.
/// </summary>
public sealed class ShippingSettings : Entity<int>
{
    /// <summary>Tablodaki tek satırın kimliği.</summary>
    public const int SingletonId = 1;

    public const decimal MaxShippingFee = 10_000m;
    public const decimal MaxFreeShippingThreshold = 1_000_000m;

    private ShippingSettings()
    {
    }

    private ShippingSettings(decimal shippingFee, decimal? freeShippingThreshold, DateTimeOffset updatedAt, Guid? updatedBy)
        : base(SingletonId)
    {
        ShippingFee = shippingFee;
        FreeShippingThreshold = freeShippingThreshold;
        UpdatedAt = updatedAt;
        UpdatedBy = updatedBy;
    }

    public decimal ShippingFee { get; private set; }

    /// <summary>Boş = ücretsiz kargo kapalı.</summary>
    public decimal? FreeShippingThreshold { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Identity.users.id bağı (son değiştiren); ilk satır yapılandırmadan oluşturulunca boştur. Veritabanında FK yoktur.</summary>
    public Guid? UpdatedBy { get; private set; }

    /// <summary>İlk satır: yapılandırmadaki değerlerle (Shipping:Fee, Shipping:FreeThreshold) bir kez oluşturulur.</summary>
    public static Result<ShippingSettings> CreateInitial(decimal shippingFee, decimal? freeShippingThreshold, DateTimeOffset now)
    {
        var validation = Validate(shippingFee, freeShippingThreshold);
        return validation.IsFailure
            ? Result.Failure<ShippingSettings>(validation.Error)
            : Result.Success(new ShippingSettings(Round(shippingFee), RoundOrNull(freeShippingThreshold), now, null));
    }

    public Result Update(decimal shippingFee, decimal? freeShippingThreshold, Guid updatedBy, DateTimeOffset now)
    {
        Guard.AgainstNullOrEmpty(updatedBy);

        var validation = Validate(shippingFee, freeShippingThreshold);
        if (validation.IsFailure)
        {
            return validation;
        }

        ShippingFee = Round(shippingFee);
        FreeShippingThreshold = RoundOrNull(freeShippingThreshold);
        UpdatedAt = now;
        UpdatedBy = updatedBy;
        return Result.Success();
    }

    private static Result Validate(decimal shippingFee, decimal? freeShippingThreshold)
    {
        if (shippingFee is < 0m or > MaxShippingFee)
        {
            return Result.Failure(OrderingErrors.InvalidShippingFee);
        }

        if (freeShippingThreshold is { } threshold && threshold is <= 0m or > MaxFreeShippingThreshold)
        {
            return Result.Failure(OrderingErrors.InvalidFreeShippingThreshold);
        }

        return Result.Success();
    }

    private static decimal Round(decimal value) => decimal.Round(value, 2, MidpointRounding.AwayFromZero);

    private static decimal? RoundOrNull(decimal? value) => value is { } v ? Round(v) : null;
}
