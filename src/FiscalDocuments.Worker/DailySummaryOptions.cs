namespace FiscalDocuments.Worker;

public sealed class DailySummaryOptions
{
    public const string Section = "DailySummary";

    // Uma fila de espera para cada item. Depois da última, a mensagem vai para a fila de erro (ADR 10)
    public TimeSpan[] RetryDelays { get; set; } = [];
}
