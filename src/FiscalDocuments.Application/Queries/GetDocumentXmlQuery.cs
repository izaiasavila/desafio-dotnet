using MediatR;

namespace FiscalDocuments.Application.Queries;

// Quem pede vai para o log, porque o XML traz nome, endereço e CPF (ADR 16)
public sealed record GetDocumentXmlQuery(Guid Id, string? RequestedBy) : IRequest<DocumentXml?>;

// O XML do excluído não é decifrado, porque ele responde 410 (ADR 12)
public sealed record DocumentXml(string AccessKey, byte[] Content, DateTimeOffset? DeletedAt);
