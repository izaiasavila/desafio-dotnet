using System.Security.Cryptography;

using FiscalDocuments.Infrastructure.Security;

using FluentAssertions;

using Microsoft.Extensions.Options;

namespace FiscalDocuments.UnitTests.Infrastructure.Security;

public class AesGcmXmlProtectorTests
{
    private const string AssociatedData = "Nfe:35260511222333000181550010000001231123456789";
    private static readonly byte[] Xml = "<nfeProc/>"u8.ToArray();

    private readonly AesGcmXmlProtector _protector = NewProtector();

    [Test]
    public void Unprotect_ReturnsTheOriginalXml()
    {
        var encrypted = _protector.Protect(Xml, AssociatedData);

        _protector.Unprotect(encrypted, AssociatedData).Should().Equal(Xml);
    }

    [Test]
    public void Protect_SameXmlTwice_GivesDifferentCiphertexts()
    {
        var first = _protector.Protect(Xml, AssociatedData);
        var second = _protector.Protect(Xml, AssociatedData);

        first.Ciphertext.Should().NotEqual(second.Ciphertext);
    }

    [Test]
    public void Unprotect_AlteredContent_Throws()
    {
        var encrypted = _protector.Protect(Xml, AssociatedData);
        encrypted.Ciphertext[0] ^= 1;

        var act = () => _protector.Unprotect(encrypted, AssociatedData);

        act.Should().Throw<AuthenticationTagMismatchException>();
    }

    [Test]
    public void Unprotect_WithOtherKey_Throws()
    {
        var encrypted = _protector.Protect(Xml, AssociatedData);

        var act = () => NewProtector().Unprotect(encrypted, AssociatedData);

        act.Should().Throw<AuthenticationTagMismatchException>();
    }

    [Test]
    public void Unprotect_ContentOfOtherDocument_Throws()
    {
        var encrypted = _protector.Protect(Xml, AssociatedData);

        var act = () => _protector.Unprotect(encrypted, "Nfe:35260511222333000181550010000001241123456780");

        act.Should().Throw<AuthenticationTagMismatchException>();
    }

    [TestCase("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=", true)]
    [TestCase("", false)]
    [TestCase("AAAAAAAAAAAAAAAAAAAAAA==", false)]
    [TestCase("não é base64", false)]
    public void HasValidKey_AcceptsOnly32BytesInBase64(string key, bool valid)
    {
        new XmlEncryptionOptions { XmlKey = key }.HasValidKey().Should().Be(valid);
    }

    private static AesGcmXmlProtector NewProtector() =>
        new(Options.Create(new XmlEncryptionOptions { XmlKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)) }));
}
