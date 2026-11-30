using FiscalDocuments.Application.Documents;
using FiscalDocuments.Application.Queries;
using FiscalDocuments.Domain.Documents;
using FiscalDocuments.Infrastructure.Security;

using Microsoft.EntityFrameworkCore;

namespace FiscalDocuments.Infrastructure.Persistence;

public sealed class DocumentQueries(FiscalDocumentsContext context, IXmlProtector protector, IDocumentReader reader) : IDocumentQueries
{
    public async Task<DocumentPage> ListAsync(DocumentFilter filter, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = context.Documents.AsNoTracking();

        if (filter.Type is { } type)
        {
            query = query.Where(d => d.Type == type);
        }

        // As datas são dias em UTC, como o IssuedAt gravado
        if (filter.IssuedFrom is { } from)
        {
            var start = new DateTimeOffset(from, TimeOnly.MinValue, TimeSpan.Zero);
            query = query.Where(d => d.IssuedAt >= start);
        }

        if (filter.IssuedTo is { } to)
        {
            var end = new DateTimeOffset(to.AddDays(1), TimeOnly.MinValue, TimeSpan.Zero);
            query = query.Where(d => d.IssuedAt < end);
        }

        if (filter.IssuerCpfCnpj is { } issuer)
        {
            query = query.Where(d => d.IssuerCpfCnpj == issuer);
        }

        if (filter.IssuerUf is { } uf)
        {
            query = query.Where(d => d.IssuerUf == uf);
        }

        if (filter.RecipientCpfCnpj is { } recipient)
        {
            query = query.Where(d => d.RecipientCpfCnpj == recipient);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(d => d.IssuedAt)
            .ThenByDescending(d => d.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(d => new DocumentListItem(d.Id, d.Type, d.AccessKey, d.IssuedAt, d.IssuerCpfCnpj, d.IssuerUf, d.RecipientCpfCnpj, d.TotalAmount, d.ReceivedAt, d.Status))
            .ToListAsync(cancellationToken);

        return new DocumentPage(items, page, pageSize, totalCount);
    }

    public async Task<DocumentDetails?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var row = await FindAsync(id, cancellationToken);
        if (row is null)
        {
            return null;
        }

        var (document, content) = row;

        // O excluído responde 410 sem o conteúdo, então o XML não precisa ser decifrado (ADR 12)
        DocumentXmlDetails? details = null;
        if (document.DeletedAt is null)
        {
            details = reader.ReadDetails(new MemoryStream(Decrypt(document, content)), document.Type);
        }

        return new DocumentDetails(
            document.Id,
            document.Type,
            document.AccessKey,
            details?.Number,
            details?.Series,
            document.IssuedAt,
            document.IssuerCpfCnpj,
            details?.IssuerName,
            document.IssuerUf,
            document.RecipientCpfCnpj,
            details?.RecipientName,
            document.TotalAmount,
            document.ReceivedAt,
            document.Status,
            document.Version,
            document.DeletedAt);
    }

    public async Task<DocumentXml?> GetXmlAsync(Guid id, CancellationToken cancellationToken)
    {
        var row = await FindAsync(id, cancellationToken);
        if (row is null)
        {
            return null;
        }

        var (document, content) = row;

        var xml = document.DeletedAt is null ? Decrypt(document, content) : [];
        return new DocumentXml(document.AccessKey, xml, document.DeletedAt);
    }

    // Inclui o excluído, que responde 410 em vez de 404. Com Single numa subconsulta, o EF gera um ROW_NUMBER
    // sobre todos os XMLs guardados; o join usa a chave primária das duas tabelas
    private Task<DocumentRow?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        (from document in context.Documents.IgnoreQueryFilters().AsNoTracking()
         join content in context.DocumentContents.AsNoTracking() on document.Id equals content.DocumentId
         where document.Id == id
         select new DocumentRow(document, content))
            .FirstOrDefaultAsync(cancellationToken);

    private sealed record DocumentRow(Document Document, DocumentContent Content);

    private byte[] Decrypt(Document document, DocumentContent content) =>
        protector.Unprotect(
            new EncryptedXml(content.Ciphertext, content.Nonce, content.Tag),
            DocumentContent.AssociatedData(document.Type, document.AccessKey));
}
