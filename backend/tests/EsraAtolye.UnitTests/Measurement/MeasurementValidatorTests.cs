using EsraAtolye.Application.Common.Messaging;
using EsraAtolye.Application.Measurement;
using EsraAtolye.Domain.Measurement;

namespace EsraAtolye.UnitTests.Measurement;

public sealed class MeasurementValidatorTests
{
    private static readonly MeasurementValidator Validator = new(
    [
        new SkirtMeasurementValidationStrategy(),
        new DressMeasurementValidationStrategy(),
        new ShirtMeasurementValidationStrategy()
    ]);

    [Theory]
    [InlineData("SKIRT", "skirt-length")]
    [InlineData("DRESS", "shoulder-to-ankle")]
    [InlineData("SHIRT", "shirt-length")]
    public void ValidateForTemplate_selects_the_strategy_by_template_code(string templateCode, string requiredCode)
    {
        var result = Validator.ValidateForTemplate(templateCode, new Dictionary<string, decimal> { ["waist"] = 70m });

        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Contains($"measurements.{requiredCode}", error.Errors.Keys);
    }

    [Fact]
    public void ValidateForTemplate_keys_start_with_measurements()
    {
        var result = Validator.ValidateForTemplate(
            "SKIRT",
            new Dictionary<string, decimal> { ["waist"] = 50m, ["hip"] = 98m, ["skirt-length"] = 60m });

        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(["measurements.waist"], error.Errors.Keys);
    }

    [Fact]
    public void ValidateProfile_checks_only_range_and_ratio_with_values_keys()
    {
        // Profil bir modele bağlı değildir: eksik zorunlu ölçü ve model dışı ölçü hatası verilmez.
        Assert.True(Validator.ValidateProfile(new Dictionary<string, decimal> { ["neck"] = 36m }).IsSuccess);

        var result = Validator.ValidateProfile(new Dictionary<string, decimal> { ["hip"] = 150m, ["bust"] = 80m, ["waist"] = 101m });

        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(["values.hip", "values.waist"], error.Errors.Keys.Order().ToArray());
    }

    [Fact]
    public void ValidateProfile_applies_the_ratio_rule_to_values_merged_with_the_current_profile()
    {
        // Profilde bel 101 var; yalnızca göğüs 80 gönderilirse birleşmiş değerlerde bel > göğüs + 20 olur.
        var current = new Dictionary<string, decimal> { ["waist"] = 101m };

        var result = Validator.ValidateProfile(new Dictionary<string, decimal> { ["bust"] = 80m }, current);

        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal(["values.waist"], error.Errors.Keys);

        // Gönderilen değer profildekinin yerine geçer.
        Assert.True(Validator.ValidateProfile(new Dictionary<string, decimal> { ["waist"] = 90m, ["bust"] = 80m }, current).IsSuccess);
    }
}
