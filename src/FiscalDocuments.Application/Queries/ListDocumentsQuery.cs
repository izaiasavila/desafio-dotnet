using FiscalDocuments.Domain.Documents;

using MediatR;

namespace FiscalDocuments.Application.Queries;

public sealed record ListDocumentsQuery(DocumentFilter Filter, int Page, int PageSize) : IRequest<DocumentPage>;

public sealed record DocumentPage(IReadOnlyList<DocumentListItem> Items, int Page, int PageSize, int TotalCount);

// Sem o XML, que fica na tabela cifrada (ADR 6)
public sealed record DocumentListItem(
    Guid Id,
    DocumentType Type,
    string AccessKey,
    DateTimeOffset IssuedAt,
    string IssuerCpfCnpj,
    string IssuerUf,
    string? RecipientCpfCnpj,
    decimal TotalAmount,
    DateTimeOffset ReceivedAt,
    DocumentStatus Status);
