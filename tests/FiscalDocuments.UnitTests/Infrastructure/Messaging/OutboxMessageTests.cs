using System.Text.Json;

using FiscalDocuments.Application.IntegrationEvents;
using FiscalDocuments.Domain.Documents;
using FiscalDocuments.Infrastructure.Messaging;

using FluentAssertions;

namespace FiscalDocuments.UnitTests.Infrastructure.Messaging;

public class OutboxMessageTests
{
    private static readonly DocumentReceived Event = new(
        Guid.CreateVersion7(), DocumentType.Nfse, new DateTimeOffset(2026, 5, 10, 14, 30, 0, TimeSpan.FromHours(-3)), "PE", 800.00m);

    // Um campo novo quebra este teste até entrar na lista, o que obriga a conferir se ele pode trazer dado pessoal (ADR 8)
    [Test]
    public void Create_DocumentReceived_HasOnlyTheAllowedFields()
    {
        var message = OutboxMessage.Create(Event, DateTimeOffset.UtcNow);

        var fields = JsonDocument.Parse(message.Payload).RootElement.EnumerateObject().Select(p => p.Name);

        fields.Should().Equal("documentId", "type", "issuedAt", "issuerUf", "totalAmount");
    }

    [Test]
    public void Create_KeepsTheTimeZoneAndWritesTheTypeAsText()
    {
        var message = OutboxMessage.Create(Event, DateTimeOffset.UtcNow);

        message.Payload.Should().Contain("\"issuedAt\":\"2026-05-10T14:30:00-03:00\"").And.Contain("\"type\":\"Nfse\"");
    }
}
