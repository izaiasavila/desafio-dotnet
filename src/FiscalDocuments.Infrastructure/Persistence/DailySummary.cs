using FiscalDocuments.Domain.Documents;

namespace FiscalDocuments.Infrastructure.Persistence;

public sealed class DailySummary
{
    public DateOnly Date { get; set; }
    public DocumentType Type { get; set; }
    public string IssuerUf { get; set; } = "";
    public int Count { get; set; }
    public decimal TotalAmount { get; set; }
}
