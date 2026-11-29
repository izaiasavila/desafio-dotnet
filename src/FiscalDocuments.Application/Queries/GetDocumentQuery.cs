using System.Text.Json.Serialization;

using FiscalDocuments.Domain.Documents;

using MediatR;

namespace FiscalDocuments.Application.Queries;

public sealed record GetDocumentQuery(Guid Id) : IRequest<DocumentDetails?>;

// O CPF sai inteiro aqui, ao contrário da listagem (ADR 13)
public sealed record DocumentDetails(
    Guid Id,
    DocumentType Type,
    string AccessKey,
    DateTimeOffset IssuedAt,
    string IssuerCpfCnpj,
    string IssuerUf,
    string? RecipientCpfCnpj,
    decimal TotalAmount,
    DateTimeOffset ReceivedAt,
    DocumentStatus Status,
    // A API manda a versão no cabeçalho ETag
    [property: JsonIgnore] uint Version,
    // O documento excluído responde 410 (ADR 12)
    [property: JsonIgnore] DateTimeOffset? DeletedAt);
