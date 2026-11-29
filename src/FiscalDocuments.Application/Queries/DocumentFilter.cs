using FiscalDocuments.Domain.Documents;

namespace FiscalDocuments.Application.Queries;

public sealed record DocumentFilter(
    DocumentType? Type,
    DateOnly? IssuedFrom,
    DateOnly? IssuedTo,
    string? IssuerCpfCnpj,
    string? IssuerUf,
    string? RecipientCpfCnpj);
