using MediatR;

namespace FiscalDocuments.Application.Queries;

public sealed class GetDocumentQueryHandler(IDocumentQueries documents) : IRequestHandler<GetDocumentQuery, DocumentDetails?>
{
    public Task<DocumentDetails?> Handle(GetDocumentQuery query, CancellationToken cancellationToken) =>
        documents.GetAsync(query.Id, cancellationToken);
}
