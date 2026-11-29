using FiscalDocuments.Application.Commands;
using FiscalDocuments.Application.IntegrationEvents;
using FiscalDocuments.Application.Summaries;
using FiscalDocuments.Domain.Documents;

using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

namespace FiscalDocuments.UnitTests.Application.Commands;

public class AddToDailySummaryCommandHandlerTests
{
    [TestCase("2026-01-02T22:30:00-03:00")]
    [TestCase("2026-01-02T00:10:00-03:00")]
    [TestCase("2026-01-02T23:59:00-05:00")]
    public async Task Handle_UsesTheDayInTheDocumentTimeZone(string issuedAt)
    {
        var summaries = Substitute.For<IDailySummaryRepository>();
        var received = new DocumentReceived(Guid.CreateVersion7(), DocumentType.Nfse, DateTimeOffset.Parse(issuedAt), "AC", 800.00m);

        await new AddToDailySummaryCommandHandler(summaries, NullLogger<AddToDailySummaryCommandHandler>.Instance).Handle(new AddToDailySummaryCommand(received), CancellationToken.None);

        await summaries.Received(1).AddAsync(received.DocumentId, new DateOnly(2026, 1, 2), DocumentType.Nfse, "AC", 800.00m, Arg.Any<CancellationToken>());
    }
}
