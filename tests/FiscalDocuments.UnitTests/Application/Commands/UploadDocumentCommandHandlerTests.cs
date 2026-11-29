using System.Text;

using FiscalDocuments.Application.Commands;
using FiscalDocuments.Application.Documents;
using FiscalDocuments.Application.IntegrationEvents;
using FiscalDocuments.Domain.Documents;
using FiscalDocuments.Domain.SeedWork;
using FiscalDocuments.Infrastructure.Xml;

using FluentAssertions;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace FiscalDocuments.UnitTests.Application.Commands;

public class UploadDocumentCommandHandlerTests
{
    private const string NfeKey = "26260511222333000181550010000001231123456789";
    private static readonly byte[] Nfe = Encoding.UTF8.GetBytes(Samples.Read("nfe.xml"));
    private static readonly DateTimeOffset Now = new(2026, 11, 29, 10, 0, 0, TimeSpan.Zero);

    private IDocumentRepository _documents = null!;
    private IOutbox _outbox = null!;
    private TimeProvider _clock = null!;
    private UploadDocumentCommandHandler _handler = null!;

    // O NUnit reaproveita a instância da classe entre os testes; criar os substitutos aqui zera as chamadas registradas
    [SetUp]
    public void SetUp()
    {
        _documents = Substitute.For<IDocumentRepository>();
        _outbox = Substitute.For<IOutbox>();
        _clock = Substitute.For<TimeProvider>();
        _clock.GetUtcNow().Returns(Now);
        _handler = new UploadDocumentCommandHandler(new DocumentReader(), _documents, _outbox, _clock);
    }

    [Test]
    public async Task Handle_NewKey_SavesTheDocument()
    {
        var result = await _handler.Handle(new UploadDocumentCommand(Nfe), CancellationToken.None);

        result.Should().BeEquivalentTo(new { Type = DocumentType.Nfe, AccessKey = NfeKey, Created = true });
        _documents.Received(1).Add(Arg.Is<Document>(d => d.AccessKey == NfeKey && d.TotalAmount == 1500.00m && d.ReceivedAt == Now), Nfe);
        await _documents.UnitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        _outbox.Received(1).Add(Arg.Is<DocumentReceived>(e =>
            e.DocumentId == result.Id && e.IssuedAt == new DateTimeOffset(2026, 5, 10, 14, 30, 0, TimeSpan.FromHours(-3)) && e.TotalAmount == 1500.00m));
    }

    [Test]
    public async Task Handle_SameXmlAgain_ReturnsTheSavedDocument()
    {
        var saved = Saved(Nfe);
        _documents.GetByAccessKeyAsync(DocumentType.Nfe, NfeKey, Arg.Any<CancellationToken>()).Returns(saved);

        var result = await _handler.Handle(new UploadDocumentCommand(Nfe), CancellationToken.None);

        result.Should().Be(new UploadDocumentResult(saved.Id, DocumentType.Nfe, NfeKey, Created: false));
        _documents.DidNotReceive().Add(Arg.Any<Document>(), Arg.Any<byte[]>());
        _outbox.DidNotReceive().Add(Arg.Any<DocumentReceived>());
    }

    [Test]
    public async Task Handle_OtherXmlWithTheSameKey_ThrowsConflict()
    {
        var saved = Saved("<outro/>"u8.ToArray());
        _documents.GetByAccessKeyAsync(DocumentType.Nfe, NfeKey, Arg.Any<CancellationToken>()).Returns(saved);

        var act = () => _handler.Handle(new UploadDocumentCommand(Nfe), CancellationToken.None);

        await act.Should().ThrowAsync<DocumentConflictException>();
    }

    [Test]
    public async Task Handle_SameXmlSavedAtTheSameTime_ReturnsTheSavedDocument()
    {
        var saved = Saved(Nfe);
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

    private static Document Saved(byte[] xml) =>
        Document.Receive(DocumentType.Nfe, NfeKey, Now, "11222333000181", "PE", "12345678000195", 1500.00m, xml, Now);
}
