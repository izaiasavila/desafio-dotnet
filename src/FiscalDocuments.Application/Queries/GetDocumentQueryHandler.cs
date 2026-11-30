using MediatR;

using Microsoft.Extensions.Logging;

namespace FiscalDocuments.Application.Queries;

public sealed class GetDocumentQueryHandler(IDocumentQueries documents, ILogger<GetDocumentQueryHandler> logger)
    : IRequestHandler<GetDocumentQuery, DocumentDetails?>
{
    public Task<DocumentDetails?> Handle(GetDocumentQuery query, CancellationToken cancellationToken)
    {
        logger.LogInformation("Documento {DocumentId} lido por {RequestedBy}", query.Id, query.RequestedBy);
        return documents.GetAsync(query.Id, cancellationToken);
    }
}
