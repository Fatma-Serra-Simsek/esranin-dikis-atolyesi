using EsraAtolye.Domain.Common;

namespace EsraAtolye.Domain.Measurement;

public static class MeasurementErrors
{
    public static readonly Error ProfileNotFound =
        Error.NotFound("Measurement.ProfileNotFound", "Kayıtlı ölçü profiliniz yok.");
}
