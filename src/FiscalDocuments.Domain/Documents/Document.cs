using System.Security.Cryptography;

namespace FiscalDocuments.Domain.Documents;

public sealed class Document
{
    private Document() { }

    public Guid Id { get; private set; }
    public DocumentType Type { get; private set; }
    public string AccessKey { get; private set; } = "";
    public DateTimeOffset IssuedAt { get; private set; }
    public string IssuerCpfCnpj { get; private set; } = "";
    public string IssuerUf { get; private set; } = "";
    public string? RecipientCpfCnpj { get; private set; }
    public decimal TotalAmount { get; private set; }
    public string XmlHash { get; private set; } = "";
    public DocumentStatus Status { get; private set; }
    public DateTimeOffset ReceivedAt { get; private set; }
    public uint Version { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }

    public static Document Receive(
        DocumentType type,
        string accessKey,
        DateTimeOffset issuedAt,
        string issuerCpfCnpj,
        string issuerUf,
        string? recipientCpfCnpj,
        decimal totalAmount,
        byte[] xml,
        DateTimeOffset now) => new()
        {
            Id = Guid.CreateVersion7(),
            Type = type,
            AccessKey = accessKey,
            // Em UTC, como o ReceivedAt; o Npgsql recusa outro fuso numa coluna timestamptz
            IssuedAt = issuedAt.ToUniversalTime(),
            IssuerCpfCnpj = issuerCpfCnpj,
            IssuerUf = issuerUf,
            RecipientCpfCnpj = recipientCpfCnpj,
            TotalAmount = totalAmount,
            XmlHash = Convert.ToHexStringLower(SHA256.HashData(xml)),
            Status = DocumentStatus.Received,
            ReceivedAt = now,
        };

    // Excluir de novo não muda a data da primeira exclusão (ADR 12)
    public void Delete(DateTimeOffset now) => DeletedAt ??= now;

    public void ChangeStatus(DocumentStatus status) => Status = status;
}
