namespace FiscalDocuments.Application.Documents;

// Só o detalhe lê estes campos, do XML guardado. Nenhum deles vai para o banco (ADR 16)
public sealed record DocumentXmlDetails(string? Number, string? Series, string? IssuerName, string? RecipientName);
