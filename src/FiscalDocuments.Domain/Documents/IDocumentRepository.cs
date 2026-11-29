using FiscalDocuments.Domain.SeedWork;

namespace FiscalDocuments.Domain.Documents;

public interface IDocumentRepository
{
    IUnitOfWork UnitOfWork { get; }

    Document Add(Document document);
}
