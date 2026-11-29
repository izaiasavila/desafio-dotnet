using FiscalDocuments.Domain.SeedWork;

namespace FiscalDocuments.Domain.Documents;

public interface IDocumentRepository
{
    IUnitOfWork UnitOfWork { get; }

    Document Add(Document document);

    Task<Document?> GetByAccessKeyAsync(DocumentType type, string accessKey, CancellationToken cancellationToken);
}
