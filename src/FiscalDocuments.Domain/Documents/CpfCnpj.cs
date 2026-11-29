using System.Diagnostics.CodeAnalysis;

namespace FiscalDocuments.Domain.Documents;

// O CPF e o CNPJ ficam gravados como vêm no XML: sem pontuação, com as letras do CNPJ alfanumérico em maiúsculas
public static class CpfCnpj
{
    // Aceita o número como aparece no documento impresso, como 12.ABC.345/01DE-35
    public static string Normalize(string value) => string.Concat(value.Where(char.IsAsciiLetterOrDigit)).ToUpperInvariant();

    // CPF é dado pessoal. A máscara é a da CGU, que esconde os 3 primeiros e os 2 últimos dígitos;
    // o CNPJ da empresa fica como está
    [return: NotNullIfNotNull(nameof(value))]
    public static string? RedactCpf(string? value) =>
        value?.Length == 11 ? $"***.{value[3..6]}.{value[6..9]}-**" : value;
}
