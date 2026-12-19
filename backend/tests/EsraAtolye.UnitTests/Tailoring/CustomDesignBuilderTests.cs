using EsraAtolye.Domain.Common;
using EsraAtolye.Domain.Tailoring;

namespace EsraAtolye.UnitTests.Tailoring;

public sealed class CustomDesignBuilderTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 19, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid FabricId = Guid.NewGuid();

    private static readonly MeasurementEntry[] SkirtMeasurements =
        [new("waist", 72m), new("hip", 98m), new("skirt-length", 60m)];

    private static readonly MeasurementEntry[] DressMeasurements =
        [new("bust", 90m), new("waist", 72m), new("hip", 98m), new("shoulder-width", 40m), new("shoulder-to-ankle", 130m)];

    private static readonly MeasurementEntry[] ShirtMeasurements =
        [new("bust", 90m), new("waist", 72m), new("shoulder-width", 40m), new("arm-length", 58m), new("shirt-length", 70m)];

    /// <summary>Her gruptan bir seçimle tam tasarım; choice verilen grupta o seçenek, diğerlerinde ilk seçenek seçilir.</summary>
    private static CustomDesignBuilder Complete(
        GarmentTemplate template,
        IEnumerable<MeasurementEntry> measurements,
        (OptionGroup Group, string Code)? choice = null)
    {
        var builder = new CustomDesignBuilder(UserId, Now)
            .WithTemplate(template)
            .WithFabric(FabricId)
            .WithMeasurements(measurements);
        foreach (var group in template.AllowedOptionGroups)
        {
            var option = choice is { } c && c.Group == group
                ? template.Options.Single(o => o.Group == group && o.Code == c.Code)
                : template.Options.First(o => o.Group == group);
            builder.WithOption(option.Id);
        }

        return builder;
    }

    private static IReadOnlyDictionary<string, string[]> Errors(Result<BuiltDesign> result)
    {
        Assert.True(result.IsFailure);
        return Assert.IsType<DesignValidationError>(result.Error).Errors;
    }

    [Fact]
    public void Complete_design_is_built_with_selections_and_measurements()
    {
        var dress = TestTemplates.Dress();

        var result = Complete(dress, DressMeasurements).Build();

        Assert.True(result.IsSuccess);
        var design = result.Value.Design;
        Assert.Equal(UserId, design.UserId);
        Assert.Equal(dress.Id, design.TemplateId);
        Assert.Equal(FabricId, design.FabricId);
        Assert.Equal(Now, design.CreatedAt);
        Assert.Equal(TestTemplates.Defaults(dress).Order(), design.Selections.Select(s => s.OptionId).Order());
        Assert.All(design.Selections, s => Assert.Equal(design.Id, s.DesignId));
        Assert.Equal(DressMeasurements, result.Value.Measurements);
    }

    [Fact]
    public void Missing_template_is_reported_on_templateId()
    {
        var result = new CustomDesignBuilder(UserId, Now).WithFabric(FabricId).Build();

        Assert.Equal(["Model seçilmedi."], Errors(result)["templateId"]);
    }

    [Fact]
    public void Missing_fabric_is_reported_on_fabricId()
    {
        var skirt = TestTemplates.Skirt();
        var builder = new CustomDesignBuilder(UserId, Now).WithTemplate(skirt).WithMeasurements(SkirtMeasurements);
        foreach (var optionId in TestTemplates.Defaults(skirt))
        {
            builder.WithOption(optionId);
        }

        var errors = Errors(builder.Build());

        Assert.Equal(["Kumaş seçilmedi."], errors["fabricId"]);
        Assert.Single(errors);
    }

    [Fact]
    public void Option_that_belongs_to_another_template_is_rejected()
    {
        var skirt = TestTemplates.Skirt();
        var dress = TestTemplates.Dress();

        var result = Complete(skirt, SkirtMeasurements)
            .WithOption(TestTemplates.Option(dress, OptionGroup.Collar, "v-neck"))
            .Build();

        Assert.Contains("Seçilen seçenek bu modele ait değil.", Errors(result)["optionIds"]);
    }

    [Fact]
    public void Sleeve_option_on_a_skirt_is_rejected()
    {
        var skirt = TestTemplates.Skirt();
        var dress = TestTemplates.Dress();

        var result = Complete(skirt, SkirtMeasurements)
            .WithOption(TestTemplates.Option(dress, OptionGroup.Sleeve, "long-sleeve"))
            .Build();

        Assert.Contains("Seçilen seçenek bu modele ait değil.", Errors(result)["optionIds"]);
    }

    [Fact]
    public void Two_options_from_the_same_group_are_rejected()
    {
        var dress = TestTemplates.Dress();

        var result = Complete(dress, DressMeasurements)
            .WithOption(TestTemplates.Option(dress, OptionGroup.Length, "maxi"))
            .Build();

        Assert.Contains("Aynı gruptan yalnızca bir seçenek seçilebilir.", Errors(result)["optionIds"]);
    }

    [Theory]
    [InlineData(OptionGroup.Collar, "Yaka seçilmedi.")]
    [InlineData(OptionGroup.Sleeve, "Kol seçilmedi.")]
    [InlineData(OptionGroup.Length, "Boy seçilmedi.")]
    [InlineData(OptionGroup.Pocket, "Cep seçilmedi.")]
    [InlineData(OptionGroup.Closure, "Kapama seçilmedi.")]
    public void Every_group_needs_a_selection(OptionGroup missingGroup, string message)
    {
        var dress = TestTemplates.Dress();
        var builder = new CustomDesignBuilder(UserId, Now)
            .WithTemplate(dress)
            .WithFabric(FabricId)
            .WithMeasurements(DressMeasurements);
        foreach (var option in dress.AllowedOptionGroups.Where(g => g != missingGroup)
                     .Select(g => dress.Options.First(o => o.Group == g)))
        {
            builder.WithOption(option.Id);
        }

        Assert.Equal([message], Errors(builder.Build())["optionIds"]);
    }

    [Fact]
    public void Missing_required_measurement_is_reported_with_its_code()
    {
        var skirt = TestTemplates.Skirt();

        var result = Complete(skirt, SkirtMeasurements.Where(m => m.Code != "waist")).Build();

        Assert.Equal(["Bel çevresi zorunlu."], Errors(result)["measurements.waist"]);
    }

    [Fact]
    public void Optional_measurement_may_be_missing()
    {
        // Gömlekte boyun çevresi isteğe bağlıdır; normal boyda kalça da istenmez.
        var shirt = TestTemplates.Shirt();

        Assert.True(Complete(shirt, ShirtMeasurements).Build().IsSuccess);
    }

    [Fact]
    public void Dress_with_long_sleeve_requires_arm_length()
    {
        var dress = TestTemplates.Dress();
        var builder = Complete(dress, DressMeasurements, (OptionGroup.Sleeve, "long-sleeve"));

        var errors = Errors(builder.Build());

        Assert.Equal(["Uzun kol seçtiğiniz için kol boyu zorunlu."], errors["measurements.arm-length"]);
    }

    [Fact]
    public void Dress_with_long_sleeve_and_arm_length_is_built()
    {
        var dress = TestTemplates.Dress();
        var builder = Complete(
            dress,
            [.. DressMeasurements, new MeasurementEntry("arm-length", 58m)],
            (OptionGroup.Sleeve, "long-sleeve"));

        Assert.True(builder.Build().IsSuccess);
    }

    [Fact]
    public void Dress_without_long_sleeve_does_not_require_arm_length()
    {
        var dress = TestTemplates.Dress();

        Assert.True(Complete(dress, DressMeasurements).Build().IsSuccess);
    }

    [Fact]
    public void Shirt_with_tunic_requires_hip()
    {
        var shirt = TestTemplates.Shirt();
        var builder = Complete(shirt, ShirtMeasurements, (OptionGroup.Length, "tunic"));

        var errors = Errors(builder.Build());

        Assert.Equal(["Tunik boy seçtiğiniz için kalça çevresi zorunlu."], errors["measurements.hip"]);
    }

    [Fact]
    public void Shirt_with_tunic_and_hip_is_built()
    {
        var shirt = TestTemplates.Shirt();
        var builder = Complete(
            shirt,
            [.. ShirtMeasurements, new MeasurementEntry("hip", 100m)],
            (OptionGroup.Length, "tunic"));

        Assert.True(builder.Build().IsSuccess);
    }

    [Fact]
    public void Builder_does_not_check_measurement_ranges()
    {
        // Aralık ve oran kontrolü Measurement'taki Strategy'nin işidir.
        var skirt = TestTemplates.Skirt();

        var result = Complete(skirt, [new("waist", 500m), new("hip", 1m), new("skirt-length", 60m)]).Build();

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void All_errors_are_collected_in_one_result()
    {
        var dress = TestTemplates.Dress();

        var errors = Errors(new CustomDesignBuilder(UserId, Now).WithTemplate(dress).Build());

        Assert.Contains("fabricId", errors.Keys);
        Assert.Contains("optionIds", errors.Keys);
        Assert.Contains("measurements.bust", errors.Keys);
        Assert.Equal(5, errors["optionIds"].Length);
    }
}
