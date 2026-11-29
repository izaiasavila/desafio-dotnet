using FiscalDocuments.Application.Documents;
using FiscalDocuments.Domain.Documents;

using MediatR;

namespace FiscalDocuments.Application.Commands;

public sealed class UploadDocumentCommandHandler(IDocumentReader reader, IDocumentRepository documents, TimeProvider clock)
    : IRequestHandler<UploadDocumentCommand, UploadDocumentResult>
{
    public async Task<UploadDocumentResult> Handle(UploadDocumentCommand command, CancellationToken cancellationToken)
    {
        using var stream = new MemoryStream(command.Xml);
        var header = reader.Read(stream);

        var document = documents.Add(Document.Receive(header.Type, header.AccessKey, command.Xml, clock.GetUtcNow()));
        await documents.UnitOfWork.SaveChangesAsync(cancellationToken);

        return new UploadDocumentResult(document.Id, document.Type, document.AccessKey);
    }
}
