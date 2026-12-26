using EsraAtolye.Domain.Measurement;

namespace EsraAtolye.UnitTests.Measurement;

public sealed class MeasurementValidationStrategyTests
{
    private static readonly Dictionary<string, decimal> ValidSkirt = new()
    {
        ["waist"] = 72m,
        ["hip"] = 98m,
        ["skirt-length"] = 60m
    };

    private static readonly Dictionary<string, decimal> ValidDress = new()
    {
        ["bust"] = 90m,
        ["waist"] = 72m,
        ["hip"] = 98m,
        ["shoulder-width"] = 40m,
        ["shoulder-to-ankle"] = 130m
    };

    private static readonly Dictionary<string, decimal> ValidShirt = new()
    {
        ["bust"] = 90m,
        ["waist"] = 72m,
        ["shoulder-width"] = 40m,
        ["arm-length"] = 58m,
        ["shirt-length"] = 70m
    };

    public static TheoryData<IMeasurementValidationStrategy, Dictionary<string, decimal>> ValidCases => new()
    {
        { new SkirtMeasurementValidationStrategy(), ValidSkirt },
        { new DressMeasurementValidationStrategy(), ValidDress },
        { new ShirtMeasurementValidationStrategy(), ValidShirt }
    };

    [Theory]
    [MemberData(nameof(ValidCases))]
    public void Valid_measurements_pass(IMeasurementValidationStrategy strategy, Dictionary<string, decimal> values)
    {
        Assert.Empty(strategy.Validate(values));
    }

    [Fact]
    public void Strategies_use_their_template_codes()
    {
        Assert.Equal("SKIRT", new SkirtMeasurementValidationStrategy().TemplateCode);
        Assert.Equal("DRESS", new DressMeasurementValidationStrategy().TemplateCode);
        Assert.Equal("SHIRT", new ShirtMeasurementValidationStrategy().TemplateCode);
    }

    // Her strateji için zorunlu ölçülerin her biri eksikken hata verilir.
    public static TheoryData<string, string> RequiredCases => new()
    {
        { "SKIRT", "waist" },
        { "SKIRT", "hip" },
        { "SKIRT", "skirt-length" },
        { "DRESS", "bust" },
        { "DRESS", "waist" },
        { "DRESS", "hip" },
        { "DRESS", "shoulder-width" },
        { "DRESS", "shoulder-to-ankle" },
        { "SHIRT", "bust" },
        { "SHIRT", "waist" },
        { "SHIRT", "shoulder-width" },
        { "SHIRT", "arm-length" },
        { "SHIRT", "shirt-length" }
    };

    [Theory]
    [MemberData(nameof(RequiredCases))]
    public void Missing_required_measurement_is_rejected(string templateCode, string code)
    {
        var values = new Dictionary<string, decimal>(ValidFor(templateCode));
        values.Remove(code);

        var errors = Create(templateCode).Validate(values);

        Assert.Single(errors);
        Assert.EndsWith("zorunlu.", Assert.Single(errors[code]));
    }

    // Her strateji için modele ait olmayan bir ölçü reddedilir.
    [Theory]
    [InlineData("SKIRT", "bust")]
    [InlineData("SKIRT", "shoulder-to-ankle")]
    [InlineData("DRESS", "neck")]
    [InlineData("DRESS", "skirt-length")]
    [InlineData("SHIRT", "shoulder-to-ankle")]
    [InlineData("SHIRT", "skirt-length")]
    public void Measurement_that_does_not_belong_to_the_model_is_rejected(string templateCode, string code)
    {
        var values = new Dictionary<string, decimal>(ValidFor(templateCode)) { [code] = 60m };

        var errors = Create(templateCode).Validate(values);

        Assert.Equal(["Bu ölçü bu modelde kullanılmıyor."], errors[code]);
    }

    [Fact]
    public void Dress_allows_missing_arm_length_but_checks_its_range()
    {
        var strategy = new DressMeasurementValidationStrategy();
        Assert.Empty(strategy.Validate(ValidDress));

        var tooShort = new Dictionary<string, decimal>(ValidDress) { ["arm-length"] = 39.9m };
        Assert.True(strategy.Validate(tooShort).ContainsKey("arm-length"));
    }

    [Fact]
    public void Shirt_allows_missing_hip_and_neck()
    {
        var errors = new ShirtMeasurementValidationStrategy().Validate(ValidShirt);

        Assert.Empty(errors);
    }

    // Her şablon için sınır değerler: alt sınır, üst sınır, bir altı, bir üstü (0,1 cm adım).
    public static TheoryData<string, string, decimal, decimal> Bounds => new()
    {
        { "SKIRT", "waist", 58m, 118m },
        { "SKIRT", "hip", 82m, 144m },
        { "SKIRT", "skirt-length", 30m, 120m },
        { "DRESS", "bust", 76m, 134m },
        { "DRESS", "waist", 58m, 118m },
        { "DRESS", "hip", 82m, 144m },
        { "DRESS", "shoulder-width", 30m, 55m },
        { "DRESS", "arm-length", 40m, 80m },
        { "DRESS", "shoulder-to-ankle", 110m, 165m },
        { "SHIRT", "bust", 76m, 134m },
        { "SHIRT", "waist", 58m, 118m },
        { "SHIRT", "hip", 82m, 144m },
        { "SHIRT", "shoulder-width", 30m, 55m },
        { "SHIRT", "arm-length", 40m, 80m },
        { "SHIRT", "neck", 28m, 55m },
        { "SHIRT", "shirt-length", 50m, 100m }
    };

    [Theory]
    [MemberData(nameof(Bounds))]
    public void Range_is_inclusive_and_rejects_one_step_outside(string templateCode, string code, decimal min, decimal max)
    {
        var strategy = Create(templateCode);

        Assert.False(HasError(strategy, code, min));
        Assert.False(HasError(strategy, code, max));
        Assert.True(HasError(strategy, code, min - 0.1m));
        Assert.True(HasError(strategy, code, max + 0.1m));
    }

    [Fact]
    public void Range_error_names_the_measurement_and_the_model_range()
    {
        var values = new Dictionary<string, decimal>(ValidSkirt) { ["waist"] = 57m };

        var errors = new SkirtMeasurementValidationStrategy().Validate(values);

        Assert.Equal(["Bel çevresi 58 ile 118 cm arasında olmalı. Yazdığınız değeri kontrol edin."], errors["waist"]);
    }

    [Fact]
    public void Value_with_more_than_one_decimal_is_rejected()
    {
        var values = new Dictionary<string, decimal>(ValidSkirt) { ["hip"] = 98.25m };

        var errors = new SkirtMeasurementValidationStrategy().Validate(values);

        Assert.True(errors.ContainsKey("hip"));
    }

    [Fact]
    public void Waist_more_than_20_cm_over_bust_is_rejected()
    {
        var values = new Dictionary<string, decimal>(ValidDress) { ["bust"] = 80m, ["waist"] = 100.1m, ["hip"] = 120m };

        var errors = new DressMeasurementValidationStrategy().Validate(values);

        Assert.Equal([MeasurementValueRules.WaistOverBustMessage], errors["waist"]);
    }

    [Fact]
    public void Waist_exactly_20_cm_over_bust_is_accepted()
    {
        var values = new Dictionary<string, decimal>(ValidDress) { ["bust"] = 80m, ["waist"] = 100m, ["hip"] = 120m };

        Assert.Empty(new DressMeasurementValidationStrategy().Validate(values));
    }

    [Fact]
    public void Waist_over_hip_times_1_2_is_rejected()
    {
        var values = new Dictionary<string, decimal>(ValidSkirt) { ["waist"] = 100m, ["hip"] = 83m };

        var errors = new SkirtMeasurementValidationStrategy().Validate(values);

        Assert.Equal([MeasurementValueRules.WaistOverHipMessage], errors["waist"]);
    }

    // Bel–göğüs kuralı elbise ve gömlekte, tam sınırda ve bir adım (0,1 cm) üstünde denenir.
    [Theory]
    [InlineData("DRESS")]
    [InlineData("SHIRT")]
    public void Waist_over_bust_limit_applies_to_dress_and_shirt(string templateCode)
    {
        var values = new Dictionary<string, decimal>(ValidFor(templateCode)) { ["bust"] = 80m, ["waist"] = 100m, ["hip"] = 120m };
        Assert.Empty(Create(templateCode).Validate(values));

        values["waist"] = 100.1m;
        var errors = Create(templateCode).Validate(values);

        Assert.Single(errors);
        Assert.Equal([MeasurementValueRules.WaistOverBustMessage], errors["waist"]);
    }

    // Bel–kalça kuralı (1,2 kat) kalça girilen her modelde, tam sınırda ve bir adım üstünde denenir: 85 × 1,2 = 102.
    [Theory]
    [InlineData("SKIRT")]
    [InlineData("DRESS")]
    [InlineData("SHIRT")]
    public void Waist_over_hip_limit_applies_to_every_model_with_hip(string templateCode)
    {
        var values = new Dictionary<string, decimal>(ValidFor(templateCode)) { ["waist"] = 102m, ["hip"] = 85m };
        if (templateCode != "SKIRT")
        {
            values["bust"] = 100m;
        }

        Assert.Empty(Create(templateCode).Validate(values));

        values["waist"] = 102.1m;
        var errors = Create(templateCode).Validate(values);

        Assert.Single(errors);
        Assert.Equal([MeasurementValueRules.WaistOverHipMessage], errors["waist"]);
    }

    [Fact]
    public void Ratio_rule_applies_only_when_both_measurements_are_given()
    {
        // Gömlekte kalça isteğe bağlıdır; kalça yokken bel–kalça oranı uygulanmaz.
        var values = new Dictionary<string, decimal>(ValidShirt) { ["bust"] = 100m, ["waist"] = 110m };

        Assert.Empty(new ShirtMeasurementValidationStrategy().Validate(values));
    }

    private static Dictionary<string, decimal> ValidFor(string templateCode) => templateCode switch
    {
        "SKIRT" => ValidSkirt,
        "DRESS" => ValidDress,
        _ => ValidShirt
    };

    private static IMeasurementValidationStrategy Create(string templateCode) => templateCode switch
    {
        "SKIRT" => new SkirtMeasurementValidationStrategy(),
        "DRESS" => new DressMeasurementValidationStrategy(),
        _ => new ShirtMeasurementValidationStrategy()
    };

    private static bool HasError(IMeasurementValidationStrategy strategy, string code, decimal value)
    {
        var values = strategy.Specs.Where(s => s.Value.IsRequired)
            .ToDictionary(s => s.Key, s => Middle(s.Value.Range));
        values[code] = value;

        // Oran kurallarına takılmamak için bel ile ilgili sınır testlerinde göğüs ve kalça en üstte tutulur.
        if (code == "waist")
        {
            if (values.ContainsKey("bust"))
            {
                values["bust"] = 134m;
            }

            if (values.ContainsKey("hip"))
            {
                values["hip"] = 144m;
            }
        }

        return strategy.Validate(values).ContainsKey(code);
    }

    private static decimal Middle(MeasurementRange range) => decimal.Round((range.Min + range.Max) / 2m, 1);
}
