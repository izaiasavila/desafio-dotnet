namespace FiscalDocuments.Application.Documents;

public interface IDocumentReader
{
    DocumentHeader Read(Stream xml);
}
