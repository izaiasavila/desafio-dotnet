using MediatR;

namespace FiscalDocuments.Application.Queries;

public sealed class ListDocumentsQueryHandler(IDocumentQueries documents) : IRequestHandler<ListDocumentsQuery, DocumentPage>
{
    public async Task<DocumentPage> Handle(ListDocumentsQuery query, CancellationToken cancellationToken)
    {
        var page = await documents.ListAsync(query.Filter, query.Page, query.PageSize, cancellationToken);

        return page with { Items = page.Items.Select(d => d with { IssuerCpfCnpj = Mask(d.IssuerCpfCnpj) }).ToList() };
    }

    // CPF é dado pessoal e aparece inteiro só no detalhe; o CNPJ da empresa fica como está
    private static string Mask(string cpfCnpj) =>
        cpfCnpj.Length == 11 ? $"{cpfCnpj[..3]}.***.***-{cpfCnpj[^2..]}" : cpfCnpj;
}
