namespace FiscalDocuments.Infrastructure.Security;

public sealed class XmlEncryptionOptions
{
    public const string Section = "Encryption";

    public string XmlKey { get; set; } = "";

    public bool HasValidKey()
    {
        var key = new byte[32];
        return Convert.TryFromBase64String(XmlKey, key, out var length) && length == key.Length;
    }
}
