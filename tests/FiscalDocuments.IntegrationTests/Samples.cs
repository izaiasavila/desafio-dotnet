namespace FiscalDocuments.IntegrationTests;

// Lê os XMLs de docs/exemplos, copiados para a pasta de saída pelo .csproj
internal static class Samples
{
    public static string Read(string fileName) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Exemplos", fileName));
}
