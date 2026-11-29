using FiscalDocuments.Domain.Documents;

using FluentAssertions;

namespace FiscalDocuments.UnitTests.Domain.Documents;

public class CpfCnpjTests
{
    [TestCase("11.222.333/0001-81", "11222333000181")]
    [TestCase("123.456.789-09", "12345678909")]
    [TestCase("12.abc.345/01de-35", "12ABC34501DE35")]
    public void Normalize_FormattedNumber_ReturnsTheStoredValue(string typed, string stored)
    {
        CpfCnpj.Normalize(typed).Should().Be(stored);
    }

    [TestCase("12345678909", "***.456.789-**")]
    [TestCase("11222333000181", "11222333000181")]
    [TestCase(null, null)]
    public void RedactCpf_HidesOnlyTheCpf(string? value, string? redacted)
    {
        CpfCnpj.RedactCpf(value).Should().Be(redacted);
    }
}
