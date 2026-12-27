using System.Reflection;
using NetArchTest.Rules;

namespace EsraAtolye.ArchitectureTests;

/// <summary>Tailoring, Measurement ve Assistant, başka bir modülün Infrastructure sınıflarını kullanmaz (g6-22).</summary>
public sealed class ModuleDependencyTests
{
    private const string InfrastructureNamespace = "EsraAtolye.Infrastructure";

    private static readonly string[] Layers =
    [
        "EsraAtolye.Domain",
        "EsraAtolye.Application",
        InfrastructureNamespace,
        "EsraAtolye.Api"
    ];

    // Modül haritası (ADR-013). Common ortak çekirdektir, bütün modüller kullanabilir.
    private static readonly string[] Modules =
    [
        "Identity",
        "Catalog",
        "Cart",
        "Ordering",
        "Payments",
        "Tailoring",
        "Measurement",
        "Notifications",
        "Administration",
        "Assistant",
        "Learning"
    ];

    public static TheoryData<string, string> ModuleLayers()
    {
        var data = new TheoryData<string, string>();
        foreach (var layer in Layers)
        {
            data.Add("Tailoring", layer);
            data.Add("Measurement", layer);
            data.Add("Assistant", layer);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(ModuleLayers))]
    public void Module_should_not_depend_on_other_modules_Infrastructure(string module, string layer)
    {
        var otherModules = Modules
            .Where(other => other != module)
            .Select(other => $"{InfrastructureNamespace}.{other}")
            .ToArray();

        var moduleTypes = Types.InAssembly(Assembly.Load(layer))
            .That()
            .ResideInNamespace($"{layer}.{module}");

        // Ad alanı değişirse kural boş kümede yeşil kalmasın.
        Assert.NotEmpty(moduleTypes.GetTypes());

        var result = moduleTypes
            .ShouldNot()
            .HaveDependencyOnAny(otherModules)
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailures(result));
    }

    private static string FormatFailures(TestResult result) =>
        "Kural ihlal eden tipler: " + string.Join(", ", result.FailingTypeNames ?? []);
}
