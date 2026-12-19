using EsraAtolye.Domain.Measurement;

namespace EsraAtolye.UnitTests.Measurement;

public sealed class MeasurementProfileTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 19, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Upsert_adds_new_codes_and_updates_existing_without_removing_others()
    {
        var profile = MeasurementProfile.Create(Guid.NewGuid(), "Benim ölçülerim", Now);
        profile.Upsert(new Dictionary<string, decimal> { ["waist"] = 70m, ["hip"] = 96m, ["skirt-length"] = 60m }, Now);

        var later = Now.AddDays(1);
        profile.Upsert(new Dictionary<string, decimal> { ["waist"] = 72.5m, ["bust"] = 90m }, later);

        var values = profile.Values.ToDictionary(v => v.MeasurementCode, v => v.ValueCm);
        Assert.Equal(72.5m, values["waist"]);
        Assert.Equal(96m, values["hip"]);
        Assert.Equal(60m, values["skirt-length"]);
        Assert.Equal(90m, values["bust"]);
        Assert.Equal(4, values.Count);
        Assert.Equal(later, profile.UpdatedAt);
        Assert.All(profile.Values, v => Assert.Equal(profile.Id, v.ProfileId));
    }

    [Fact]
    public void Rename_trims_and_updates_time()
    {
        var profile = MeasurementProfile.Create(Guid.NewGuid(), "Benim ölçülerim", Now);

        profile.Rename("  Kış ölçüleri ", Now.AddHours(1));

        Assert.Equal("Kış ölçüleri", profile.Name);
        Assert.Equal(Now.AddHours(1), profile.UpdatedAt);
    }
}
