using FiscalDocuments.Application.Queries;
using FiscalDocuments.Domain.Documents;

using FluentAssertions;

using NSubstitute;

namespace FiscalDocuments.UnitTests.Application.Queries;

public class ListDocumentsQueryHandlerTests
{
    [TestCase("12345678901", "123.***.***-01")]
    [TestCase("11222333000181", "11222333000181")]
    public async Task Handle_MasksOnlyTheCpf(string issuer, string listed)
    {
        var item = new DocumentListItem(Guid.CreateVersion7(), DocumentType.Nfse, "chave", DateTimeOffset.UtcNow, issuer, "PE", 10.00m, DateTimeOffset.UtcNow);
        var documents = Substitute.For<IDocumentQueries>();
        documents.ListAsync(Arg.Any<DocumentFilter>(), 1, 20, Arg.Any<CancellationToken>()).Returns(new DocumentPage([item], 1, 20, 1));

        var page = await new ListDocumentsQueryHandler(documents).Handle(
            new ListDocumentsQuery(new DocumentFilter(null, null, null, null, null), 1, 20), CancellationToken.None);

        page.Items.Should().ContainSingle().Which.IssuerCpfCnpj.Should().Be(listed);
    }
}
