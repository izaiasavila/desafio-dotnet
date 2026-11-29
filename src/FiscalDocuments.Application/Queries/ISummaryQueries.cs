namespace FiscalDocuments.Application.Queries;

public interface ISummaryQueries
{
    Task<IReadOnlyList<DailySummaryItem>> ListAsync(DateOnly date, string? issuerUf, CancellationToken cancellationToken);
}
