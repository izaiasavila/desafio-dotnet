using Scalar.AspNetCore;

namespace FiscalDocuments.Api;

public static class OpenApiExtensions
{
    public static IServiceCollection AddDefaultOpenApi(this IServiceCollection services) =>
        services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
        {
            document.Info.Title = "FiscalDocuments API";
            document.Info.Description = "Recebe XMLs de NF-e, CT-e e NFS-e, consulta, altera e exclui os documentos e mostra o resumo diário.";
            return Task.CompletedTask;
        }));

    // Só em desenvolvimento: a descrição da API em /openapi/v1.json e a tela em /scalar
    public static WebApplication UseDefaultOpenApi(this WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.MapScalarApiReference(options =>
            {
                options.Title = "FiscalDocuments API";
                // Sem a barra de ferramentas, o chat de IA, a telemetria e as fontes baixadas de CDN
                options.ShowDeveloperTools = DeveloperToolsVisibility.Never;
                options.Agent = new ScalarAgentOptions { Disabled = true };
                options.Telemetry = false;
                options.DefaultFonts = false;
            });
        }

        return app;
    }
}
