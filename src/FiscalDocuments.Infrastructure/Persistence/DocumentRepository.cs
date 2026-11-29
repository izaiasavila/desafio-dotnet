using FiscalDocuments.Domain.Documents;
using FiscalDocuments.Domain.SeedWork;

using Microsoft.EntityFrameworkCore;

namespace FiscalDocuments.Infrastructure.Persistence;

public sealed class DocumentRepository(FiscalDocumentsContext context) : IDocumentRepository
{
    public IUnitOfWork UnitOfWork => context;

    public Document Add(Document document) => context.Documents.Add(document).Entity;

    public Task<Document?> GetByAccessKeyAsync(DocumentType type, string accessKey, CancellationToken cancellationToken) =>
        context.Documents.FirstOrDefaultAsync(d => d.Type == type && d.AccessKey == accessKey, cancellationToken);
}
