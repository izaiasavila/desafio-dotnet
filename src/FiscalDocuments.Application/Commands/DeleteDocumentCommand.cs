using MediatR;

namespace FiscalDocuments.Application.Commands;

// Devolve false quando o documento não existe
public sealed record DeleteDocumentCommand(Guid Id) : IRequest<bool>;
