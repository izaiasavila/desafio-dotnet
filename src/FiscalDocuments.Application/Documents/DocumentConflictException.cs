namespace FiscalDocuments.Application.Documents;

public sealed class DocumentConflictException(string message) : Exception(message);
