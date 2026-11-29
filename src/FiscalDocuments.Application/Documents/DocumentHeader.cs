using FiscalDocuments.Domain.Documents;

namespace FiscalDocuments.Application.Documents;

public sealed record DocumentHeader(DocumentType Type, string AccessKey);
