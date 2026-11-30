using MediatR;

using Microsoft.Extensions.Logging;

namespace FiscalDocuments.Application.Queries;

public sealed class GetDocumentXmlQueryHandler(IDocumentQueries documents, ILogger<GetDocumentXmlQueryHandler> logger)
    : IRequestHandler<GetDocumentXmlQuery, DocumentXml?>
{
    public Task<DocumentXml?> Handle(GetDocumentXmlQuery query, CancellationToken cancellationToken)
    {
        logger.LogInformation("XML do documento {DocumentId} baixado por {RequestedBy}", query.Id, query.RequestedBy);
        return documents.GetXmlAsync(query.Id, cancellationToken);
    }
}
