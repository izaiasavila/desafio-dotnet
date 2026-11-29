using System.ComponentModel;

using FiscalDocuments.Domain.Documents;

using Microsoft.AspNetCore.Mvc;

namespace FiscalDocuments.Api.Apis;

// Os nomes na URL seguem o JSON da resposta
public sealed record ListDocumentsRequest(
    [FromQuery(Name = "type")][property: Description("Nfe, Cte ou Nfse")] DocumentType? Type = null,
    [FromQuery(Name = "issuedFrom")][property: Description("Primeiro dia da emissão, em UTC")] DateOnly? IssuedFrom = null,
    [FromQuery(Name = "issuedTo")][property: Description("Último dia da emissão, em UTC")] DateOnly? IssuedTo = null,
    [FromQuery(Name = "issuerCpfCnpj")][property: Description("CPF ou CNPJ do emitente, com ou sem pontuação")] string? IssuerCpfCnpj = null,
    [FromQuery(Name = "issuerUf")][property: Description("UF do emitente")] string? IssuerUf = null,
    [FromQuery(Name = "recipientCpfCnpj")][property: Description("CPF ou CNPJ do destinatário, com ou sem pontuação")] string? RecipientCpfCnpj = null,
    [FromQuery(Name = "page")][property: Description("Começa em 1"), DefaultValue(1)] int Page = 1,
    [FromQuery(Name = "pageSize")][property: Description("De 1 a 100"), DefaultValue(20)] int PageSize = 20);
