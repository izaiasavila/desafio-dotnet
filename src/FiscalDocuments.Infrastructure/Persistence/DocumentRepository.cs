using FiscalDocuments.Domain.Documents;
using FiscalDocuments.Domain.SeedWork;

namespace FiscalDocuments.Infrastructure.Persistence;

public sealed class DocumentRepository(FiscalDocumentsContext context) : IDocumentRepository
{
    public IUnitOfWork UnitOfWork => context;

    public Document Add(Document document) => context.Documents.Add(document).Entity;
}
