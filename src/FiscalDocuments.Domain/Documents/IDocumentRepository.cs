using FiscalDocuments.Domain.SeedWork;

namespace FiscalDocuments.Domain.Documents;

public interface IDocumentRepository
{
    IUnitOfWork UnitOfWork { get; }

    Document Add(Document document, byte[] xml);

    Task<Document?> GetByAccessKeyAsync(DocumentType type, string accessKey, CancellationToken cancellationToken);

    Task<Document?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
