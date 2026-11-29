using System.Text;

using FiscalDocuments.Application.Commands;
using FiscalDocuments.Application.Documents;
using FiscalDocuments.Domain.Documents;
using FiscalDocuments.Domain.SeedWork;
using FiscalDocuments.Infrastructure.Xml;

using FluentAssertions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace FiscalDocuments.UnitTests.Application.Commands;

public class UploadDocumentCommandHandlerTests
{
    private const string NfeKey = "35260511222333000181550010000001231123456789";
    private static readonly byte[] Nfe = Encoding.UTF8.GetBytes($"""<nfeProc xmlns="http://www.portalfiscal.inf.br/nfe"><NFe><infNFe Id="NFe{NfeKey}"/></NFe></nfeProc>""");
    private static readonly DateTimeOffset Now = new(2026, 11, 29, 10, 0, 0, TimeSpan.Zero);

    private IDocumentRepository _documents = null!;
    private TimeProvider _clock = null!;
    private UploadDocumentCommandHandler _handler = null!;

    // O NUnit reaproveita a instância da classe entre os testes; criar os substitutos aqui zera as chamadas registradas
    [SetUp]
    public void SetUp()
    {
        _documents = Substitute.For<IDocumentRepository>();
        _clock = Substitute.For<TimeProvider>();
        _clock.GetUtcNow().Returns(Now);
        _handler = new UploadDocumentCommandHandler(new DocumentReader(), _documents, _clock);
    }

    [Test]
    public async Task Handle_NewKey_SavesTheDocument()
    {
        var result = await _handler.Handle(new UploadDocumentCommand(Nfe), CancellationToken.None);

        result.Should().BeEquivalentTo(new { Type = DocumentType.Nfe, AccessKey = NfeKey, Created = true });
        _documents.Received(1).Add(Arg.Is<Document>(d => d.AccessKey == NfeKey && d.ReceivedAt == Now), Nfe);
        await _documents.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Handle_SameXmlAgain_ReturnsTheSavedDocument()
    {
        var saved = Document.Receive(DocumentType.Nfe, NfeKey, Nfe, Now);
        _documents.GetByAccessKeyAsync(DocumentType.Nfe, NfeKey, Arg.Any<CancellationToken>()).Returns(saved);

        var result = await _handler.Handle(new UploadDocumentCommand(Nfe), CancellationToken.None);

        result.Should().Be(new UploadDocumentResult(saved.Id, DocumentType.Nfe, NfeKey, Created: false));
        _documents.DidNotReceive().Add(Arg.Any<Document>(), Arg.Any<byte[]>());
    }

    [Test]
    public async Task Handle_OtherXmlWithTheSameKey_ThrowsConflict()
    {
        var saved = Document.Receive(DocumentType.Nfe, NfeKey, "<outro/>"u8.ToArray(), Now);
        _documents.GetByAccessKeyAsync(DocumentType.Nfe, NfeKey, Arg.Any<CancellationToken>()).Returns(saved);

        var act = () => _handler.Handle(new UploadDocumentCommand(Nfe), CancellationToken.None);

        await act.Should().ThrowAsync<DocumentConflictException>();
    }

    [Test]
    public async Task Handle_SameXmlSavedAtTheSameTime_ReturnsTheSavedDocument()
    {
        var saved = Document.Receive(DocumentType.Nfe, NfeKey, Nfe, Now);
        _documents.GetByAccessKeyAsync(DocumentType.Nfe, NfeKey, Arg.Any<CancellationToken>()).Returns((Document?)null, saved);
        _documents.UnitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new DuplicateKeyException(new Exception()));

        var result = await _handler.Handle(new UploadDocumentCommand(Nfe), CancellationToken.None);

        result.Should().Be(new UploadDocumentResult(saved.Id, DocumentType.Nfe, NfeKey, Created: false));
    }

    [Test]
    public async Task Handle_InvalidXml_SavesNothing()
    {
        var act = () => _handler.Handle(new UploadDocumentCommand("não é xml"u8.ToArray()), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidDocumentException>();
        _documents.DidNotReceive().Add(Arg.Any<Document>(), Arg.Any<byte[]>());
    }
}
