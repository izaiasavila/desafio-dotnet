using System.Text;

using FiscalDocuments.Application.Documents;
using FiscalDocuments.Domain.Documents;
using FiscalDocuments.Infrastructure.Xml;

using FluentAssertions;

namespace FiscalDocuments.UnitTests.Infrastructure.Xml;

public class DocumentReaderTests
{
    private const string NfeKey = "35260511222333000181550010000001231123456789";
    private const string NfeAlphanumericCnpjKey = "35260512ABC34501DE35550010000001241876543210";
    private const string CteKey = "35260511222333000181570010000000101112233442";
    private const string NfseKey = "35503082111222333000181000000000012326050000000017";

    private readonly DocumentReader _reader = new();

    [TestCase($"""<nfeProc xmlns="http://www.portalfiscal.inf.br/nfe"><NFe><infNFe Id="NFe{NfeKey}"/></NFe></nfeProc>""", DocumentType.Nfe, NfeKey)]
    [TestCase($"""<nfeProc xmlns="http://www.portalfiscal.inf.br/nfe"><NFe><infNFe Id="NFe{NfeAlphanumericCnpjKey}"/></NFe></nfeProc>""", DocumentType.Nfe, NfeAlphanumericCnpjKey)]
    [TestCase($"""<cteProc xmlns="http://www.portalfiscal.inf.br/cte"><CTe><infCte Id="CTe{CteKey}"/></CTe></cteProc>""", DocumentType.Cte, CteKey)]
    [TestCase($"""<NFSe xmlns="http://www.sped.fazenda.gov.br/nfse"><infNFSe Id="NFS{NfseKey}"/></NFSe>""", DocumentType.Nfse, NfseKey)]
    public void Read_SupportedDocument_ReturnsTypeAndKey(string xml, DocumentType type, string key)
    {
        _reader.Read(ToStream(xml)).Should().Be(new DocumentHeader(type, key));
    }

    [TestCase("não é xml", "não é XML")]
    [TestCase("""<!DOCTYPE x [<!ENTITY e SYSTEM "file:///etc/passwd">]><x>&e;</x>""", "tem DTD")]
    [TestCase("""<procEventoNFe xmlns="http://www.portalfiscal.inf.br/nfe"><evento/></procEventoNFe>""", "é um evento")]
    [TestCase($"""<NFe xmlns="http://www.portalfiscal.inf.br/nfe"><infNFe Id="NFe{NfeKey}"/></NFe>""", "não tem o protocolo de autorização")]
    [TestCase("""<nfeProc xmlns="http://www.portalfiscal.inf.br/nfe"><NFe><infNFe/></NFe></nfeProc>""", "não tem a chave")]
    [TestCase("""<nfeProc xmlns="http://www.portalfiscal.inf.br/nfe"><NFe><infNFe Id="NFe123"/></NFe></nfeProc>""", "a chave é curta")]
    [TestCase("""<nfeProc xmlns="http://www.portalfiscal.inf.br/nfe"><NFe><infNFe Id="NFe35260511222333000181550010000001231123456A89"/></NFe></nfeProc>""", "tem letra fora do CNPJ")]
    public void Read_InvalidDocument_ThrowsInvalidDocumentException(string xml, string reason)
    {
        var act = () => _reader.Read(ToStream(xml));

        act.Should().Throw<InvalidDocumentException>(reason);
    }

    private static MemoryStream ToStream(string xml) => new(Encoding.UTF8.GetBytes(xml));
}
