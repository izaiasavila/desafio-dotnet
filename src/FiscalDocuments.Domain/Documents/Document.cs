namespace FiscalDocuments.Domain.Documents;

public sealed class Document
{
    private Document() { }

    public Guid Id { get; private set; }
    public DocumentType Type { get; private set; }
    public string AccessKey { get; private set; } = "";
    public byte[] Xml { get; private set; } = [];
    public DateTimeOffset ReceivedAt { get; private set; }

    public static Document Receive(DocumentType type, string accessKey, byte[] xml, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(),
        Type = type,
        AccessKey = accessKey,
        Xml = xml,
        ReceivedAt = now,
    };
}
