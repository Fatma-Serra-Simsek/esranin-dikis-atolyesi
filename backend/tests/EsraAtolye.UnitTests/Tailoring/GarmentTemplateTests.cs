using EsraAtolye.Domain.Common;
using EsraAtolye.Domain.Tailoring;

namespace EsraAtolye.UnitTests.Tailoring;

public sealed class GarmentTemplateTests
{
    [Theory]
    [InlineData(TemplateCodes.Skirt, typeof(SkirtTemplate))]
    [InlineData(TemplateCodes.Dress, typeof(DressTemplate))]
    [InlineData(TemplateCodes.Shirt, typeof(ShirtTemplate))]
    public void Factory_creates_the_right_subclass_for_each_code(string code, Type expectedType)
    {
        var id = Guid.NewGuid();

        var result = GarmentTemplateFactory.Create(code, "Model", id);

        Assert.True(result.IsSuccess);
        Assert.IsType(expectedType, result.Value);
        Assert.Equal(code, result.Value.Code);
        Assert.Equal(id, result.Value.Id);
    }

    [Theory]
    [InlineData("PANTS")]
    [InlineData("dress")]
    [InlineData("")]
    public void Factory_rejects_unknown_code(string code)
    {
        var result = GarmentTemplateFactory.Create(code, "Model");

        Assert.True(result.IsFailure);
        Assert.Equal("Tailoring.UnknownTemplate", result.Error.Code);
    }

    [Theory]
    [InlineData(TemplateCodes.Skirt, new[] { OptionGroup.Length, OptionGroup.Pocket, OptionGroup.Closure })]
    [InlineData(TemplateCodes.Dress, new[] { OptionGroup.Collar, OptionGroup.Sleeve, OptionGroup.Length, OptionGroup.Pocket, OptionGroup.Closure })]
    [InlineData(TemplateCodes.Shirt, new[] { OptionGroup.Collar, OptionGroup.Sleeve, OptionGroup.Length, OptionGroup.Pocket, OptionGroup.Closure })]
    public void Allowed_groups_match_the_shared_decisions_table(string code, OptionGroup[] expected)
    {
        var template = GarmentTemplateFactory.Create(code, "Model").Value;

        Assert.Equal(expected, template.AllowedOptionGroups);
    }

    [Fact]
    public void Skirt_rejects_collar_and_sleeve_options()
    {
        var skirt = GarmentTemplateFactory.Create(TemplateCodes.Skirt, "Etek").Value;

        var collar = skirt.AddOption(OptionGroup.Collar, "round-neck", "Yuvarlak yaka");
        var sleeve = skirt.AddOption(OptionGroup.Sleeve, "short-sleeve", "Kısa kol");

        Assert.Equal("Tailoring.OptionGroupNotAllowed", collar.Error.Code);
        Assert.Equal("Tailoring.OptionGroupNotAllowed", sleeve.Error.Code);
        Assert.Empty(skirt.Options);
    }

    [Fact]
    public void Same_option_code_cannot_be_added_twice_in_a_group()
    {
        var dress = GarmentTemplateFactory.Create(TemplateCodes.Dress, "Elbise").Value;
        Assert.True(dress.AddOption(OptionGroup.Length, "midi", "Midi").IsSuccess);

        var duplicate = dress.AddOption(OptionGroup.Length, "midi", "Midi");

        Assert.Equal("Tailoring.DuplicateOptionCode", duplicate.Error.Code);
        Assert.Single(dress.Options);
    }

    [Theory]
    [InlineData("Long-Sleeve")]
    [InlineData("long_sleeve")]
    [InlineData("long sleeve")]
    [InlineData("-long")]
    public void Option_code_must_be_lowercase_kebab_case(string code)
    {
        var dress = GarmentTemplateFactory.Create(TemplateCodes.Dress, "Elbise").Value;

        var result = dress.AddOption(OptionGroup.Sleeve, code, "Uzun kol");

        Assert.Equal("Tailoring.InvalidOptionCode", result.Error.Code);
    }

    [Fact]
    public void FindOption_returns_the_option_or_an_error()
    {
        var shirt = GarmentTemplateFactory.Create(TemplateCodes.Shirt, "Gömlek").Value;
        var option = shirt.AddOption(OptionGroup.Pocket, "chest-pocket", "Göğüs cebi").Value;

        Assert.Same(option, shirt.FindOption(option.Id).Value);
        Assert.Equal("Tailoring.OptionNotFound", shirt.FindOption(Guid.NewGuid()).Error.Code);
    }

    public static TheoryData<string, Dictionary<string, bool>> MeasurementTable => new()
    {
        {
            TemplateCodes.Skirt,
            new Dictionary<string, bool>
            {
                [MeasurementCodes.Waist] = true,
                [MeasurementCodes.Hip] = true,
                [MeasurementCodes.SkirtLength] = true
            }
        },
        {
            TemplateCodes.Dress,
            new Dictionary<string, bool>
            {
                [MeasurementCodes.Bust] = true,
                [MeasurementCodes.Waist] = true,
                [MeasurementCodes.Hip] = true,
                [MeasurementCodes.ShoulderWidth] = true,
                [MeasurementCodes.ArmLength] = false,
                [MeasurementCodes.ShoulderToAnkle] = true
            }
        },
        {
            TemplateCodes.Shirt,
            new Dictionary<string, bool>
            {
                [MeasurementCodes.Bust] = true,
                [MeasurementCodes.Waist] = true,
                [MeasurementCodes.Hip] = false,
                [MeasurementCodes.ShoulderWidth] = true,
                [MeasurementCodes.ArmLength] = true,
                [MeasurementCodes.Neck] = false,
                [MeasurementCodes.ShirtLength] = true
            }
        }
    };

    [Theory]
    [MemberData(nameof(MeasurementTable))]
    public void Measurement_list_matches_the_shared_decisions_table(string code, Dictionary<string, bool> expected)
    {
        var template = GarmentTemplateFactory.Create(code, "Model").Value;

        template.SyncMeasurements();

        var actual = template.Measurements.ToDictionary(m => m.MeasurementCode, m => m.IsRequired);
        Assert.Equal(expected.OrderBy(e => e.Key), actual.OrderBy(a => a.Key));
        Assert.All(template.Measurements, m => Assert.Equal(template.Id, m.TemplateId));
    }

    [Fact]
    public void SyncMeasurements_is_idempotent()
    {
        var dress = GarmentTemplateFactory.Create(TemplateCodes.Dress, "Elbise").Value;

        dress.SyncMeasurements();
        dress.SyncMeasurements();

        Assert.Equal(6, dress.Measurements.Count);
    }

    [Fact]
    public void Every_measurement_code_used_by_templates_is_known()
    {
        foreach (var code in TemplateCodes.All)
        {
            var template = GarmentTemplateFactory.Create(code, "Model").Value;
            Assert.All(template.MeasurementRules.Keys, key => Assert.True(MeasurementCodes.IsKnown(key)));
        }
    }
}
