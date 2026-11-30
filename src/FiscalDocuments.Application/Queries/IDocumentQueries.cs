namespace FiscalDocuments.Application.Queries;

// Leitura para a API, separada do repositório, que carrega o documento para os comandos alterarem
public interface IDocumentQueries
{
    Task<DocumentPage> ListAsync(DocumentFilter filter, int page, int pageSize, CancellationToken cancellationToken);

    Task<DocumentDetails?> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<DocumentXml?> GetXmlAsync(Guid id, CancellationToken cancellationToken);
}
