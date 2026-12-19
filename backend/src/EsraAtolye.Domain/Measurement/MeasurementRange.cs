namespace EsraAtolye.Domain.Measurement;

/// <summary>Bir ölçünün bir modeldeki alt ve üst sınırı (cm, uçlar dahil).</summary>
public sealed record MeasurementRange(decimal Min, decimal Max)
{
    public bool Contains(decimal value) => value >= Min && value <= Max;

    public static MeasurementRange Widest(MeasurementRange left, MeasurementRange right) =>
        new(Math.Min(left.Min, right.Min), Math.Max(left.Max, right.Max));
}

/// <summary>Bir ölçünün bir modeldeki kuralı: aralık ve zorunlu olup olmadığı.</summary>
public sealed record MeasurementSpec(MeasurementRange Range, bool IsRequired);
