namespace FiscalDocuments.Domain.SeedWork;

// Lançada quando o registro mudou depois de lido, pela versão (ADR 12)
public sealed class ConcurrencyException(Exception? innerException = null)
    : Exception("O registro mudou depois de lido", innerException);
