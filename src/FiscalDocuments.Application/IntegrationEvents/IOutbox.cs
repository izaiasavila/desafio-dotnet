namespace FiscalDocuments.Application.IntegrationEvents;

// O evento é gravado no mesmo SaveChanges do documento e publicado depois (ADR 7)
public interface IOutbox
{
    void Add<TEvent>(TEvent integrationEvent) where TEvent : notnull;
}
