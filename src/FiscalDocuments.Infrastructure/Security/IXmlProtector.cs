namespace FiscalDocuments.Infrastructure.Security;

public sealed record EncryptedXml(byte[] Ciphertext, byte[] Nonce, byte[] Tag);

public interface IXmlProtector
{
    EncryptedXml Protect(byte[] xml, string associatedData);

    byte[] Unprotect(EncryptedXml encrypted, string associatedData);
}
