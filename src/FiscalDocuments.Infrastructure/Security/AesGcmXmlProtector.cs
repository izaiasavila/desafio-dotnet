using System.Security.Cryptography;
using System.Text;

using Microsoft.Extensions.Options;

namespace FiscalDocuments.Infrastructure.Security;

public sealed class AesGcmXmlProtector(IOptions<XmlEncryptionOptions> options) : IXmlProtector
{
    private readonly byte[] _key = Convert.FromBase64String(options.Value.XmlKey);

    public EncryptedXml Protect(byte[] xml, string associatedData)
    {
        var nonce = RandomNumberGenerator.GetBytes(AesGcm.NonceByteSizes.MaxSize);
        var tag = new byte[AesGcm.TagByteSizes.MaxSize];
        var ciphertext = new byte[xml.Length];

        using var aes = new AesGcm(_key, tag.Length);
        aes.Encrypt(nonce, xml, ciphertext, tag, Encoding.UTF8.GetBytes(associatedData));

        return new EncryptedXml(ciphertext, nonce, tag);
    }

    public byte[] Unprotect(EncryptedXml encrypted, string associatedData)
    {
        var xml = new byte[encrypted.Ciphertext.Length];

        using var aes = new AesGcm(_key, encrypted.Tag.Length);
        aes.Decrypt(encrypted.Nonce, encrypted.Ciphertext, encrypted.Tag, xml, Encoding.UTF8.GetBytes(associatedData));

        return xml;
    }
}
