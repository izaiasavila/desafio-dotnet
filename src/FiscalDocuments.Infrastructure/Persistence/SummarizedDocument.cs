namespace FiscalDocuments.Infrastructure.Persistence;

// Documentos que já entraram no resumo; uma mensagem repetida não soma de novo
public sealed class SummarizedDocument
{
    public Guid DocumentId { get; set; }
}
