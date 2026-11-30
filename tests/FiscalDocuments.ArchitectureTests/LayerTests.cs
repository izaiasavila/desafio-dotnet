using System.Reflection;

using FiscalDocuments.Application;
using FiscalDocuments.Domain.Documents;
using FiscalDocuments.Infrastructure;

using FluentAssertions;

using NetArchTest.Rules;

namespace FiscalDocuments.ArchitectureTests;

// Cada camada só conhece as de dentro (ADR 2)
public class LayerTests
{
    private const string Application = "FiscalDocuments.Application";
    private const string Infrastructure = "FiscalDocuments.Infrastructure";
    private const string Api = "FiscalDocuments.Api";
    private const string Worker = "FiscalDocuments.Worker";

    [Test]
    public void Domain_DependsOnNoOtherLayerAndNoFramework() =>
        ShouldNotDependOn(typeof(Document).Assembly, Application, Infrastructure, Api, Worker, "Microsoft.EntityFrameworkCore", "MediatR");

    [Test]
    public void Application_DependsOnlyOnTheDomain() =>
        ShouldNotDependOn(typeof(Application.Extensions).Assembly, Infrastructure, Api, Worker, "Microsoft.EntityFrameworkCore");

    [Test]
    public void Infrastructure_DoesNotDependOnTheApiOrTheWorker() =>
        ShouldNotDependOn(typeof(Infrastructure.Extensions).Assembly, Api, Worker);

    private static void ShouldNotDependOn(Assembly assembly, params string[] namespaces) =>
        Types.InAssembly(assembly).ShouldNot().HaveDependencyOnAny(namespaces).GetResult().FailingTypeNames.Should().BeNullOrEmpty();
}
