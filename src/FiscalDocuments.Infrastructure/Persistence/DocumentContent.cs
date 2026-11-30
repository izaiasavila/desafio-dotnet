using FiscalDocuments.Domain.Documents;

namespace FiscalDocuments.Infrastructure.Persistence;

public sealed class DocumentContent
{
    public Guid DocumentId { get; set; }
    public byte[] Ciphertext { get; set; } = [];
    public byte[] Nonce { get; set; } = [];
    public byte[] Tag { get; set; } = [];

    // O conteúdo só decifra com este mesmo texto, o que impede usar o XML de outro documento
    // Mudar o formato deixa ilegíveis os XMLs já gravados
    public static string AssociatedData(DocumentType type, string accessKey) => $"{type}:{accessKey}";
}
