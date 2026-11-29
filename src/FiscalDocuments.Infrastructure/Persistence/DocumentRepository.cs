using FiscalDocuments.Domain.Documents;
using FiscalDocuments.Domain.SeedWork;
using FiscalDocuments.Infrastructure.Security;

using Microsoft.EntityFrameworkCore;

namespace FiscalDocuments.Infrastructure.Persistence;

public sealed class DocumentRepository(FiscalDocumentsContext context, IXmlProtector protector) : IDocumentRepository
{
    public IUnitOfWork UnitOfWork => context;

    public Document Add(Document document, byte[] xml)
    {
        // O conteúdo só decifra com este mesmo texto, o que impede usar o XML de outro documento
        // Mudar o formato deixa ilegíveis os XMLs já gravados
        var encrypted = protector.Protect(xml, $"{document.Type}:{document.AccessKey}");

        context.DocumentContents.Add(new DocumentContent
        {
            DocumentId = document.Id,
            Ciphertext = encrypted.Ciphertext,
            Nonce = encrypted.Nonce,
            Tag = encrypted.Tag,
        });

        return context.Documents.Add(document).Entity;
    }

    // Os dois enxergam o documento excluído: o reenvio precisa responder 409 e excluir de novo precisa achá-lo
    public Task<Document?> GetByAccessKeyAsync(DocumentType type, string accessKey, CancellationToken cancellationToken) =>
        context.Documents.IgnoreQueryFilters().FirstOrDefaultAsync(d => d.Type == type && d.AccessKey == accessKey, cancellationToken);

    public Task<Document?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        context.Documents.IgnoreQueryFilters().FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
}
