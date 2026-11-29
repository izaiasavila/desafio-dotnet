using FiscalDocuments.Domain.Documents;

namespace FiscalDocuments.Application.Summaries;

public interface IDailySummaryRepository
{
    // Soma o documento no resumo do dia uma vez só; devolve false se ele já tinha sido somado
    Task<bool> AddAsync(Guid documentId, DateOnly date, DocumentType type, string issuerUf, decimal totalAmount, CancellationToken cancellationToken);
}
