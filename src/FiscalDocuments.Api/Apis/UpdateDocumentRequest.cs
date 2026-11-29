using FiscalDocuments.Domain.Documents;

namespace FiscalDocuments.Api.Apis;

public sealed record UpdateDocumentRequest(DocumentStatus Status);
