using FiscalDocuments.Domain.Documents;

namespace FiscalDocuments.Application.IntegrationEvents;

// Sem chave de acesso nem emitente, que podem trazer CPF (ADR 8)
public sealed record DocumentReceived(
    Guid DocumentId,
    DocumentType Type,
    DateTimeOffset IssuedAt,
    string IssuerUf,
    decimal TotalAmount);
