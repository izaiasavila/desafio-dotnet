using FiscalDocuments.Domain.Documents;

namespace FiscalDocuments.Application.Documents;

public sealed record DocumentHeader(
    DocumentType Type,
    string AccessKey,
    DateTimeOffset IssuedAt,
    string IssuerCpfCnpj,
    string IssuerUf,
    string? RecipientCpfCnpj,
    decimal TotalAmount);
