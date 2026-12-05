using System.Reflection;
using NetArchTest.Rules;

namespace EsraAtolye.ArchitectureTests;

public sealed class LayerDependencyTests
{
    private const string DomainNamespace = "EsraAtolye.Domain";
    private const string ApplicationNamespace = "EsraAtolye.Application";
    private const string InfrastructureNamespace = "EsraAtolye.Infrastructure";
    private const string ApiNamespace = "EsraAtolye.Api";

    [Fact]
    public void Domain_should_not_depend_on_Application_Infrastructure_or_Api()
    {
        var result = Types.InAssembly(Assembly.Load(DomainNamespace))
            .ShouldNot()
            .HaveDependencyOnAny(ApplicationNamespace, InfrastructureNamespace, ApiNamespace)
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailures(result));
    }

    [Fact]
    public void Application_should_not_depend_on_Infrastructure_or_Api()
    {
        var result = Types.InAssembly(Assembly.Load(ApplicationNamespace))
            .ShouldNot()
            .HaveDependencyOnAny(InfrastructureNamespace, ApiNamespace)
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailures(result));
    }

    private static string FormatFailures(TestResult result) =>
        "Kural ihlal eden tipler: " + string.Join(", ", result.FailingTypeNames ?? []);
}
