using FiscalDocuments.Application.Queries;

using Microsoft.EntityFrameworkCore;

namespace FiscalDocuments.Infrastructure.Persistence;

public sealed class SummaryQueries(FiscalDocumentsContext context) : ISummaryQueries
{
    public async Task<IReadOnlyList<DailySummaryItem>> ListAsync(DateOnly date, string? issuerUf, CancellationToken cancellationToken)
    {
        var query = context.DailySummaries.Where(s => s.Date == date);

        if (issuerUf is not null)
        {
            query = query.Where(s => s.IssuerUf == issuerUf);
        }

        return await query
            .OrderBy(s => s.IssuerUf)
            .ThenBy(s => s.Type)
            .Select(s => new DailySummaryItem(s.Date, s.Type, s.IssuerUf, s.Count, s.TotalAmount))
            .ToListAsync(cancellationToken);
    }
}
