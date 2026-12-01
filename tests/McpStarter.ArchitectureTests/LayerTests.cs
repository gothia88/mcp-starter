using System.Reflection;
using NetArchTest.Rules;
using Shouldly;
using Xunit;

namespace McpStarter.ArchitectureTests;

public class LayerTests
{
    private static readonly Assembly SharedKernelAssembly = typeof(McpStarter.SharedKernel.Error).Assembly;
    private static readonly Assembly DomainAssembly = typeof(McpStarter.Domain.Notes.Note).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(McpStarter.Application.DependencyInjection).Assembly;
    private static readonly Assembly InfrastructureAssembly = typeof(McpStarter.Infrastructure.DependencyInjection).Assembly;

    [Fact]
    public void SharedKernel_ShouldNotDependOn_AnyOtherLayer()
    {
        AssertNoDependency(
            SharedKernelAssembly,
            "McpStarter.Domain",
            "McpStarter.Application",
            "McpStarter.Infrastructure",
            "McpStarter.Server");
    }

    [Fact]
    public void Domain_ShouldNotDependOn_OuterLayers()
    {
        AssertNoDependency(
            DomainAssembly,
            "McpStarter.Application",
            "McpStarter.Infrastructure",
            "McpStarter.Server");
    }

    [Fact]
    public void Application_ShouldNotDependOn_InfrastructureOrServer()
    {
        AssertNoDependency(
            ApplicationAssembly,
            "McpStarter.Infrastructure",
            "McpStarter.Server");
    }

    /// <summary>
    /// The architectural heart of this starter: only the Server (the MCP adapter) may
    /// know about the Model Context Protocol. Domain logic stays transport-agnostic, so
    /// the same use cases can later be exposed over HTTP, gRPC or a CLI.
    /// </summary>
    [Fact]
    public void InnerLayers_ShouldNotDependOn_McpSdk()
    {
        foreach (Assembly assembly in new[] { SharedKernelAssembly, DomainAssembly, ApplicationAssembly, InfrastructureAssembly })
        {
            AssertNoDependency(assembly, "ModelContextProtocol");
        }
    }

    private static void AssertNoDependency(Assembly assembly, params string[] forbidden)
    {
        foreach (string dependency in forbidden)
        {
            TestResult result = Types.InAssembly(assembly)
                .Should()
                .NotHaveDependencyOn(dependency)
                .GetResult();

            result.IsSuccessful.ShouldBeTrue(
                $"Assembly '{assembly.GetName().Name}' must not depend on '{dependency}'.");
        }
    }
}
