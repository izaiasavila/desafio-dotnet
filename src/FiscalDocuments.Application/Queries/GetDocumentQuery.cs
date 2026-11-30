using System.Text.Json.Serialization;

using FiscalDocuments.Domain.Documents;

using MediatR;

namespace FiscalDocuments.Application.Queries;

// Quem pede vai para o log, porque o detalhe mostra o nome e o CPF inteiros (ADR 16)
public sealed record GetDocumentQuery(Guid Id, string? RequestedBy) : IRequest<DocumentDetails?>;

// O CPF sai inteiro aqui, ao contrário da listagem (ADR 13). Número, série e nomes vêm do XML guardado (ADR 16)
public sealed record DocumentDetails(
    Guid Id,
    DocumentType Type,
    string AccessKey,
    string? Number,
    string? Series,
    DateTimeOffset IssuedAt,
    string IssuerCpfCnpj,
    string? IssuerName,
    string IssuerUf,
    string? RecipientCpfCnpj,
    string? RecipientName,
    decimal TotalAmount,
    DateTimeOffset ReceivedAt,
    DocumentStatus Status,
    // A API manda a versão no cabeçalho ETag
    [property: JsonIgnore] uint Version,
    // O documento excluído responde 410 (ADR 12)
    [property: JsonIgnore] DateTimeOffset? DeletedAt);
