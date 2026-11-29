using FiscalDocuments.Domain.Documents;

using MediatR;

namespace FiscalDocuments.Application.Queries;

public sealed class ListDocumentsQueryHandler(IDocumentQueries documents) : IRequestHandler<ListDocumentsQuery, DocumentPage>
{
    public async Task<DocumentPage> Handle(ListDocumentsQuery query, CancellationToken cancellationToken)
    {
        var page = await documents.ListAsync(query.Filter, query.Page, query.PageSize, cancellationToken);

        // O CPF não sai inteiro na listagem
        return page with
        {
            Items = page.Items
                .Select(d => d with { IssuerCpfCnpj = CpfCnpj.RedactCpf(d.IssuerCpfCnpj), RecipientCpfCnpj = CpfCnpj.RedactCpf(d.RecipientCpfCnpj) })
                .ToList(),
        };
    }
}
