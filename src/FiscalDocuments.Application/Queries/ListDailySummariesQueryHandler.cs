using MediatR;

namespace FiscalDocuments.Application.Queries;

public sealed class ListDailySummariesQueryHandler(ISummaryQueries summaries) : IRequestHandler<ListDailySummariesQuery, IReadOnlyList<DailySummaryItem>>
{
    public Task<IReadOnlyList<DailySummaryItem>> Handle(ListDailySummariesQuery query, CancellationToken cancellationToken) =>
        summaries.ListAsync(query.Date, query.IssuerUf, cancellationToken);
}
