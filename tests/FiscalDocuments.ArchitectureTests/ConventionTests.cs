using FluentAssertions;

using MediatR;

using NetArchTest.Rules;

namespace FiscalDocuments.ArchitectureTests;

public class ConventionTests
{
    [Test]
    public void Handlers_AreSealedAndNamedAfterTheirRole() =>
        Types.InAssembly(typeof(Application.Extensions).Assembly)
            .That().ImplementInterface(typeof(IRequestHandler<,>)).Or().ImplementInterface(typeof(IRequestHandler<>))
            .Should().BeSealed().And().HaveNameEndingWith("Handler")
            .GetResult().FailingTypeNames.Should().BeNullOrEmpty();

    // Como no eShop: a interface de leitura na Application e a consulta ao banco na Infrastructure
    [Test]
    public void Queries_AreDeclaredInTheApplicationAndImplementedInPersistence()
    {
        Types.InAssembly(typeof(Application.Extensions).Assembly)
            .That().AreInterfaces().And().HaveNameEndingWith("Queries")
            .Should().ResideInNamespace("FiscalDocuments.Application.Queries")
            .GetResult().FailingTypeNames.Should().BeNullOrEmpty();

        Types.InAssembly(typeof(Infrastructure.Extensions).Assembly)
            .That().AreClasses().And().HaveNameEndingWith("Queries")
            .Should().ResideInNamespace("FiscalDocuments.Infrastructure.Persistence")
            .GetResult().FailingTypeNames.Should().BeNullOrEmpty();
    }
}
