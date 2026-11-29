namespace FiscalDocuments.Domain.SeedWork;

// Lançada pelo IUnitOfWork quando a gravação bate num índice único
public sealed class DuplicateKeyException(Exception innerException)
    : Exception("A gravação violou um índice único", innerException);
