using FiscalDocuments.Domain.Documents;

using MediatR;

namespace FiscalDocuments.Application.Commands;

public sealed record UploadDocumentCommand(byte[] Xml) : IRequest<UploadDocumentResult>;

public sealed record UploadDocumentResult(Guid Id, DocumentType Type, string AccessKey, bool Created);
