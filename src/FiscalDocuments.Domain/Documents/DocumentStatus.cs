namespace FiscalDocuments.Domain.Documents;

// Status interno do escritório. Ele muda depois da gravação; os dados fiscais, não (ADR 12)
public enum DocumentStatus
{
    Received = 1,
    Checked = 2,
}
