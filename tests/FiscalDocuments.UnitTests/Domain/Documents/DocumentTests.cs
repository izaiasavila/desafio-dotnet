using FiscalDocuments.Domain.Documents;

using FluentAssertions;

namespace FiscalDocuments.UnitTests.Domain.Documents;

public class DocumentTests
{
    [Test]
    public void Delete_Twice_KeepsTheFirstDate()
    {
        var document = Document.Receive(DocumentType.Nfe, "chave", DateTimeOffset.UtcNow, "11222333000181", "PE", null, 10.00m, [1], DateTimeOffset.UtcNow);
        var first = new DateTimeOffset(2026, 5, 11, 9, 0, 0, TimeSpan.Zero);

        document.Delete(first);
        document.Delete(first.AddHours(1));

        document.DeletedAt.Should().Be(first);
    }

    [Test]
    public void Receive_NewDocument_StartsAsReceived()
    {
        var document = Document.Receive(DocumentType.Nfe, "chave", DateTimeOffset.UtcNow, "11222333000181", "PE", null, 10.00m, [1], DateTimeOffset.UtcNow);

        document.Status.Should().Be(DocumentStatus.Received);
    }
}
