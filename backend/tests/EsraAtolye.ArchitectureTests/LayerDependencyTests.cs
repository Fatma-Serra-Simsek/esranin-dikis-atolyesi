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

    [Fact]
    public void Infrastructure_should_not_depend_on_Api()
    {
        var result = Types.InAssembly(Assembly.Load(InfrastructureNamespace))
            .ShouldNot()
            .HaveDependencyOn(ApiNamespace)
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailures(result));
    }

    [Theory]
    [InlineData(DomainNamespace)]
    [InlineData(ApplicationNamespace)]
    [InlineData(InfrastructureNamespace)]
    [InlineData(ApiNamespace)]
    public void Layers_should_not_depend_on_MediatR_or_AutoMapper(string assemblyName)
    {
        var result = Types.InAssembly(Assembly.Load(assemblyName))
            .ShouldNot()
            .HaveDependencyOnAny("MediatR", "AutoMapper")
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailures(result));
    }

    private static string FormatFailures(TestResult result) =>
        "Kural ihlal eden tipler: " + string.Join(", ", result.FailingTypeNames ?? []);
}
