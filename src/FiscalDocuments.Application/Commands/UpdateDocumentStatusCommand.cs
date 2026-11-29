using FiscalDocuments.Domain.Documents;

using MediatR;

namespace FiscalDocuments.Application.Commands;

// Version é a que o cliente leu no ETag; devolve a nova, ou null quando o documento não existe
public sealed record UpdateDocumentStatusCommand(Guid Id, DocumentStatus Status, uint Version) : IRequest<uint?>;
