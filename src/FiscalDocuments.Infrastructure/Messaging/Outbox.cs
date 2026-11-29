using FiscalDocuments.Application.IntegrationEvents;
using FiscalDocuments.Infrastructure.Persistence;

namespace FiscalDocuments.Infrastructure.Messaging;

public sealed class Outbox(FiscalDocumentsContext context, TimeProvider clock) : IOutbox
{
    public void Add<TEvent>(TEvent integrationEvent) where TEvent : notnull =>
        context.OutboxMessages.Add(OutboxMessage.Create(integrationEvent, clock.GetUtcNow()));
}
