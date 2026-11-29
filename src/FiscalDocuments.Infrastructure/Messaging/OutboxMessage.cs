using System.Text.Json;
using System.Text.Json.Serialization;

namespace FiscalDocuments.Infrastructure.Messaging;

public sealed class OutboxMessage
{
    // O consumidor lê o evento com as mesmas opções
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public Guid Id { get; set; }
    public string Type { get; set; } = "";
    public string Payload { get; set; } = "";
    public DateTimeOffset OccurredAt { get; set; }
    public DateTimeOffset? SentAt { get; set; }

    public static OutboxMessage Create<TEvent>(TEvent integrationEvent, DateTimeOffset now) where TEvent : notnull => new()
    {
        Id = Guid.CreateVersion7(),
        Type = typeof(TEvent).Name,
        Payload = JsonSerializer.Serialize(integrationEvent, JsonOptions),
        OccurredAt = now,
    };
}
