using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

using FiscalDocuments.Application.Documents;
using FiscalDocuments.Domain.Documents;

namespace FiscalDocuments.Infrastructure.Xml;

public sealed class DocumentReader : IDocumentReader
{
    private const string NfeNamespace = "http://www.portalfiscal.inf.br/nfe";
    private const string CteNamespace = "http://www.portalfiscal.inf.br/cte";
    private const string NfseNamespace = "http://www.sped.fazenda.gov.br/nfse";

    // NF-e e CT-e: formato oficial do XSD (TChDFe), 44 posições com CNPJ alfanumérico
    private const string NfeCteKey = "[0-9]{6}[A-Z0-9]{12}[0-9]{26}";

    // NFS-e Padrão Nacional: 50 posições, com a inscrição federal alfanumérica
    private const string NfseKey = "[0-9]{9}[A-Z0-9]{14}[0-9]{27}";

    public DocumentHeader Read(Stream xml)
    {
        XElement root;
        try
        {
            // O XmlReader padrão recusa DTD (XXE); o XDocument.Load(stream) direto aceitaria
            using var reader = XmlReader.Create(xml);
            root = XDocument.Load(reader).Root!;
        }
        catch (XmlException)
        {
            throw new InvalidDocumentException("O arquivo não é um XML válido");
        }

        // NF-e:  <nfeProc xmlns="http://www.portalfiscal.inf.br/nfe"><NFe><infNFe Id="NFe + chave de 44">
        // CT-e:  <cteProc xmlns="http://www.portalfiscal.inf.br/cte"><CTe><infCte Id="CTe + chave de 44">
        // NFS-e: <NFSe xmlns="http://www.sped.fazenda.gov.br/nfse"><infNFSe Id="NFS + chave de 50">
        var (type, infoTag, idPattern) = (root.Name.NamespaceName, root.Name.LocalName) switch
        {
            (NfeNamespace, "nfeProc") => (DocumentType.Nfe, "infNFe", $"^NFe({NfeCteKey})$"),
            (CteNamespace, "cteProc") => (DocumentType.Cte, "infCte", $"^CTe({NfeCteKey})$"),
            (NfseNamespace, "NFSe") => (DocumentType.Nfse, "infNFSe", $"^NFS({NfseKey})$"),
            _ => throw new InvalidDocumentException($"Documento não suportado: {root.Name.LocalName}"),
        };

        var id = root.Descendants(root.Name.Namespace + infoTag).FirstOrDefault()?.Attribute("Id")?.Value ?? "";
        var match = Regex.Match(id, idPattern);

        if (!match.Success)
        {
            throw new InvalidDocumentException("Chave de acesso ausente ou fora do formato");
        }

        return new DocumentHeader(type, match.Groups[1].Value);
    }
}
