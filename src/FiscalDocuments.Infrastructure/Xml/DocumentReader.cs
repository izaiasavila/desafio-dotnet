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
        var root = Load(xml);

        // NF-e:  <nfeProc xmlns="http://www.portalfiscal.inf.br/nfe"><NFe><infNFe Id="NFe + chave de 44">
        // CT-e:  <cteProc xmlns="http://www.portalfiscal.inf.br/cte"><CTe><infCte Id="CTe + chave de 44">
        // NFS-e: <NFSe xmlns="http://www.sped.fazenda.gov.br/nfse"><infNFSe Id="NFS + chave de 50">
        // Quem recebe a nota: o destinatário na NF-e e no CT-e, o tomador do serviço na NFS-e
        var (type, infoTag, idPattern, totalTag, recipientTag) = (root.Name.NamespaceName, root.Name.LocalName) switch
        {
            (NfeNamespace, "nfeProc") => (DocumentType.Nfe, "infNFe", $"^NFe({NfeCteKey})$", "vNF", "dest"),
            (CteNamespace, "cteProc") => (DocumentType.Cte, "infCte", $"^CTe({NfeCteKey})$", "vTPrest", "dest"),
            (NfseNamespace, "NFSe") => (DocumentType.Nfse, "infNFSe", $"^NFS({NfseKey})$", "vServ", "toma"),
            _ => throw new InvalidDocumentException($"Documento não suportado: {root.Name.LocalName}"),
        };

        XNamespace ns = root.Name.Namespace;
        var info = root.Descendants(ns + infoTag).FirstOrDefault();
        var match = Regex.Match(info?.Attribute("Id")?.Value ?? "", idPattern);

        if (info is null || !match.Success)
        {
            throw new InvalidDocumentException("Chave de acesso ausente ou fora do formato");
        }

        var emit = info.Element(ns + "emit");
        // O emitente pode ser pessoa física, como o prestador autônomo da NFS-e
        var issuer = emit?.Element(ns + "CNPJ") ?? emit?.Element(ns + "CPF");
        var uf = emit?.Descendants(ns + "UF").FirstOrDefault();
        var issuedAt = info.Descendants(ns + "dhEmi").FirstOrDefault();
        var total = info.Descendants(ns + totalTag).FirstOrDefault();
        // A NFS-e pode não identificar o tomador, ou identificá-lo só pelo número estrangeiro
        var recipientNode = info.Descendants(ns + recipientTag).FirstOrDefault();
        var recipient = recipientNode?.Element(ns + "CNPJ") ?? recipientNode?.Element(ns + "CPF");

        if (issuer is null || uf is null || issuedAt is null || total is null)
        {
            throw new InvalidDocumentException("Documento sem emitente, UF, data de emissão ou valor total");
        }

        try
        {
            // Os casts do XElement usam os formatos do XSD: data com fuso e decimal com ponto
            return new DocumentHeader(type, match.Groups[1].Value, (DateTimeOffset)issuedAt, issuer.Value, uf.Value, recipient?.Value, (decimal)total);
        }
        catch (FormatException)
        {
            throw new InvalidDocumentException("Data de emissão ou valor total fora do formato");
        }
    }

    // Só o detalhe chama, com o XML guardado, que o Read já validou no envio (ADR 16)
    public DocumentXmlDetails ReadDetails(Stream xml, DocumentType type)
    {
        var root = Load(xml);
        XNamespace ns = root.Name.Namespace;

        // Na NFS-e, a série vem da DPS, que fica dentro da nota
        var (numberTag, recipientTag) = type switch
        {
            DocumentType.Nfe => ("nNF", "dest"),
            DocumentType.Cte => ("nCT", "dest"),
            _ => ("nNFSe", "toma"),
        };

        return new DocumentXmlDetails(
            root.Descendants(ns + numberTag).FirstOrDefault()?.Value,
            root.Descendants(ns + "serie").FirstOrDefault()?.Value,
            root.Descendants(ns + "emit").FirstOrDefault()?.Element(ns + "xNome")?.Value,
            root.Descendants(ns + recipientTag).FirstOrDefault()?.Element(ns + "xNome")?.Value);
    }

    private static XElement Load(Stream xml)
    {
        try
        {
            // O XmlReader padrão recusa DTD (XXE); o XDocument.Load(stream) direto aceitaria
            using var reader = XmlReader.Create(xml);
            return XDocument.Load(reader).Root!;
        }
        catch (XmlException)
        {
            throw new InvalidDocumentException("O arquivo não é um XML válido");
        }
    }
}
