using FiscalDocuments.Domain.Documents;

using MediatR;

namespace FiscalDocuments.Application.Queries;

public sealed record ListDailySummariesQuery(DateOnly Date, string? IssuerUf) : IRequest<IReadOnlyList<DailySummaryItem>>;

// Uma linha por tipo e UF do emitente no dia da emissão (ADR 9)
public sealed record DailySummaryItem(DateOnly Date, DocumentType Type, string IssuerUf, int Count, decimal TotalAmount);
