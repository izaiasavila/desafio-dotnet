namespace FiscalDocuments.Application.Documents;

public sealed class InvalidDocumentException(string message) : Exception(message);
