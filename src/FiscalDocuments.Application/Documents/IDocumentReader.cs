using FiscalDocuments.Domain.Documents;

namespace FiscalDocuments.Application.Documents;

public interface IDocumentReader
{
    DocumentHeader Read(Stream xml);

    DocumentXmlDetails ReadDetails(Stream xml, DocumentType type);
}
