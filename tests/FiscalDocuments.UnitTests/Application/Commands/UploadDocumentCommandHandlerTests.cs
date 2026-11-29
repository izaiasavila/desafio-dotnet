using System.Text;

using FiscalDocuments.Application.Commands;
using FiscalDocuments.Application.Documents;
using FiscalDocuments.Domain.Documents;
using FiscalDocuments.Infrastructure.Xml;

using FluentAssertions;

using NSubstitute;

namespace FiscalDocuments.UnitTests.Application.Commands;

public class UploadDocumentCommandHandlerTests
{
    private const string NfeKey = "35260511222333000181550010000001231123456789";
    private static readonly byte[] Nfe = Encoding.UTF8.GetBytes($"""<nfeProc xmlns="http://www.portalfiscal.inf.br/nfe"><NFe><infNFe Id="NFe{NfeKey}"/></NFe></nfeProc>""");
    private static readonly DateTimeOffset Now = new(2026, 11, 29, 10, 0, 0, TimeSpan.Zero);

    private readonly IDocumentRepository _documents = Substitute.For<IDocumentRepository>();
    private readonly TimeProvider _clock = Substitute.For<TimeProvider>();
    private UploadDocumentCommandHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _documents.Add(Arg.Any<Document>()).Returns(call => call.Arg<Document>());
        _clock.GetUtcNow().Returns(Now);
        _handler = new UploadDocumentCommandHandler(new DocumentReader(), _documents, _clock);
    }

    [Test]
    public async Task Handle_ValidXml_SavesTheDocument()
    {
        var result = await _handler.Handle(new UploadDocumentCommand(Nfe), CancellationToken.None);

        result.Type.Should().Be(DocumentType.Nfe);
        result.AccessKey.Should().Be(NfeKey);
        _documents.Received(1).Add(Arg.Is<Document>(d => d.AccessKey == NfeKey && d.Xml == Nfe && d.ReceivedAt == Now));
        await _documents.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Handle_InvalidXml_SavesNothing()
    {
        var act = () => _handler.Handle(new UploadDocumentCommand("não é xml"u8.ToArray()), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidDocumentException>();
        _documents.DidNotReceive().Add(Arg.Any<Document>());
    }
}
