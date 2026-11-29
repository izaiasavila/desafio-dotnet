namespace FiscalDocuments.Infrastructure.Persistence;

public sealed class DocumentContent
{
    public Guid DocumentId { get; set; }
    public byte[] Ciphertext { get; set; } = [];
    public byte[] Nonce { get; set; } = [];
    public byte[] Tag { get; set; } = [];
}
