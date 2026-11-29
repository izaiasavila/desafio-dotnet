using FiscalDocuments.Application.Documents;
using FiscalDocuments.Domain.Documents;
using FiscalDocuments.Domain.SeedWork;

using MediatR;

namespace FiscalDocuments.Application.Commands;

public sealed class UploadDocumentCommandHandler(IDocumentReader reader, IDocumentRepository documents, TimeProvider clock)
    : IRequestHandler<UploadDocumentCommand, UploadDocumentResult>
{
    public async Task<UploadDocumentResult> Handle(UploadDocumentCommand command, CancellationToken cancellationToken)
    {
        using var stream = new MemoryStream(command.Xml);
        var header = reader.Read(stream);
        var received = Document.Receive(
            header.Type,
            header.AccessKey,
            header.IssuedAt,
            header.IssuerCpfCnpj,
            header.IssuerUf,
            header.TotalAmount,
            command.Xml,
            clock.GetUtcNow());

        var existing = await documents.GetByAccessKeyAsync(received.Type, received.AccessKey, cancellationToken);

        if (existing is null)
        {
            documents.Add(received, command.Xml);

            try
            {
                await documents.UnitOfWork.SaveChangesAsync(cancellationToken);
                return new UploadDocumentResult(received.Id, received.Type, received.AccessKey, Created: true);
            }
            catch (DuplicateKeyException)
            {
                // Um envio simultâneo com a mesma chave gravou primeiro
                existing = await documents.GetByAccessKeyAsync(received.Type, received.AccessKey, cancellationToken);
            }
        }

        if (existing!.XmlHash != received.XmlHash)
        {
            throw new DocumentConflictException("Essa chave de acesso já foi recebida com outro conteúdo");
        }

        return new UploadDocumentResult(existing.Id, existing.Type, existing.AccessKey, Created: false);
    }
}
