using FiscalDocuments.Application.Queries;

using Microsoft.EntityFrameworkCore;

namespace FiscalDocuments.Infrastructure.Persistence;

public sealed class DocumentQueries(FiscalDocumentsContext context) : IDocumentQueries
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

    public Task<DocumentDetails?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        context.Documents
            .IgnoreQueryFilters()
            .Where(d => d.Id == id)
            .Select(d => new DocumentDetails(
                d.Id, d.Type, d.AccessKey, d.IssuedAt, d.IssuerCpfCnpj, d.IssuerUf, d.RecipientCpfCnpj, d.TotalAmount, d.ReceivedAt, d.Status, d.Version, d.DeletedAt))
            .FirstOrDefaultAsync(cancellationToken);
}
