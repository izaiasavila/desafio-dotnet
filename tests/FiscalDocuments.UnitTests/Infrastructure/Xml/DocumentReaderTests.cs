using System.Text;

using FiscalDocuments.Application.Documents;
using FiscalDocuments.Domain.Documents;
using FiscalDocuments.Infrastructure.Xml;

using FluentAssertions;

namespace FiscalDocuments.UnitTests.Infrastructure.Xml;

public class DocumentReaderTests
{
    private const string NfeKey = "26260511222333000181550010000001231123456789";
    private const string NfeAlphanumericCnpjKey = "26260512ABC34501DE35550010000001241876543210";
    private const string CteKey = "26260511222333000181570010000000101112233442";
    private const string NfseKey = "26116062111222333000181000000000012326050000000017";

    private static readonly DateTimeOffset IssuedAt = new(2026, 5, 10, 14, 30, 0, TimeSpan.FromHours(-3));

    private readonly DocumentReader _reader = new();

    [TestCase("nfe.xml", DocumentType.Nfe, NfeKey, "12345678000195", 1500.00)]
    [TestCase("cte.xml", DocumentType.Cte, CteKey, "12345678000195", 320.50)]
    [TestCase("nfse.xml", DocumentType.Nfse, NfseKey, "98765432100", 800.00)]
    public void Read_Sample_ReturnsTheHeader(string fileName, DocumentType type, string key, string recipient, decimal totalAmount)
    {
        var header = _reader.Read(ToStream(Samples.Read(fileName)));

        header.Should().Be(new DocumentHeader(type, key, IssuedAt, "11222333000181", "PE", recipient, totalAmount));
    }

    [TestCase("nfe.xml", DocumentType.Nfe, "123", "Cliente Exemplo Ltda")]
    [TestCase("cte.xml", DocumentType.Cte, "10", "Cliente Exemplo Ltda")]
    [TestCase("nfse.xml", DocumentType.Nfse, "123", "Pessoa Exemplo")]
    public void ReadDetails_Sample_ReturnsNumberSeriesAndNames(string fileName, DocumentType type, string number, string recipientName)
    {
        var details = _reader.ReadDetails(ToStream(Samples.Read(fileName)), type);

        details.Should().Be(new DocumentXmlDetails(number, "1", "Empresa Exemplo Ltda", recipientName));
    }

    [Test]
    public void Read_NfseWithoutTaker_ReturnsNoRecipient()
    {
        var xml = Samples.Read("nfse.xml").Replace("<CPF>98765432100</CPF>", "<NIF>123456</NIF>");

        _reader.Read(ToStream(xml)).RecipientCpfCnpj.Should().BeNull();
    }

    [Test]
    public void Read_NfseFromAnIndividual_ReturnsTheCpf()
    {
        var xml = Samples.Read("nfse.xml").Replace("<CNPJ>11222333000181</CNPJ>", "<CPF>12345678909</CPF>");

        _reader.Read(ToStream(xml)).IssuerCpfCnpj.Should().Be("12345678909");
    }

    [Test]
    public void Read_NfeWithAlphanumericCnpj_ReturnsTheKey()
    {
        var xml = Samples.Read("nfe.xml").Replace(NfeKey, NfeAlphanumericCnpjKey);

        _reader.Read(ToStream(xml)).AccessKey.Should().Be(NfeAlphanumericCnpjKey);
    }

    [TestCase("não é xml", "não é XML")]
    [TestCase("""<!DOCTYPE x [<!ENTITY e SYSTEM "file:///etc/passwd">]><x>&e;</x>""", "tem DTD")]
    [TestCase("""<procEventoNFe xmlns="http://www.portalfiscal.inf.br/nfe"><evento/></procEventoNFe>""", "é um evento")]
    [TestCase($"""<NFe xmlns="http://www.portalfiscal.inf.br/nfe"><infNFe Id="NFe{NfeKey}"/></NFe>""", "não tem o protocolo de autorização")]
    [TestCase("""<nfeProc xmlns="http://www.portalfiscal.inf.br/nfe"><NFe><infNFe/></NFe></nfeProc>""", "não tem a chave")]
    [TestCase("""<nfeProc xmlns="http://www.portalfiscal.inf.br/nfe"><NFe><infNFe Id="NFe123"/></NFe></nfeProc>""", "a chave é curta")]
    [TestCase("""<nfeProc xmlns="http://www.portalfiscal.inf.br/nfe"><NFe><infNFe Id="NFe26260511222333000181550010000001231123456A89"/></NFe></nfeProc>""", "tem letra fora do CNPJ")]
    public void Read_InvalidDocument_ThrowsInvalidDocumentException(string xml, string reason)
    {
        var act = () => _reader.Read(ToStream(xml));

        act.Should().Throw<InvalidDocumentException>(reason);
    }

    [TestCase("<dhEmi>2026-05-10T14:30:00-03:00</dhEmi>", "", "não tem a data")]
    [TestCase("<dhEmi>2026-05-10T14:30:00-03:00</dhEmi>", "<dhEmi>10/05/2026</dhEmi>", "a data está fora do formato")]
    [TestCase("<vNF>1500.00</vNF>", "<vNF>1.500,00</vNF>", "o valor usa vírgula")]
    [TestCase("<UF>PE</UF>", "", "não tem a UF")]
    [TestCase("<CNPJ>11222333000181</CNPJ>", "", "não tem CNPJ nem CPF")]
    public void Read_NfeWithBrokenField_ThrowsInvalidDocumentException(string field, string replacement, string reason)
    {
        var act = () => _reader.Read(ToStream(Samples.Read("nfe.xml").Replace(field, replacement)));

        act.Should().Throw<InvalidDocumentException>(reason);
    }

    private static MemoryStream ToStream(string xml) => new(Encoding.UTF8.GetBytes(xml));
}
