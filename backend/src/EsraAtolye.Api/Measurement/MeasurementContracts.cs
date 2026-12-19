using EsraAtolye.Application.Measurement;

namespace EsraAtolye.Api.Measurement;

public sealed record MeasurementValueRequest(string MeasurementCode, decimal ValueCm);

public sealed record MeasurementProfileRequest(string? Name, IReadOnlyList<MeasurementValueRequest>? Values);

public sealed record MeasurementValueResponse(string MeasurementCode, decimal ValueCm)
{
    public static MeasurementValueResponse FromDto(MeasurementValueDto dto) => new(dto.MeasurementCode, dto.ValueCm);
}

public sealed record MeasurementProfileResponse(
    Guid Id,
    string Name,
    IReadOnlyList<MeasurementValueResponse> Values,
    DateTimeOffset UpdatedAt)
{
    public static MeasurementProfileResponse FromDto(MeasurementProfileDto dto) =>
        new(dto.Id, dto.Name, dto.Values.Select(MeasurementValueResponse.FromDto).ToArray(), dto.UpdatedAt);
}
