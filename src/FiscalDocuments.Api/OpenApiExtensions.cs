using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;

using Scalar.AspNetCore;

namespace FiscalDocuments.Api;

public static class OpenApiExtensions
{
    private static readonly Dictionary<string, string> ResponseDescriptions = new()
    {
        ["200"] = "Sucesso",
        ["201"] = "Documento gravado",
        ["204"] = "Feito, sem corpo na resposta",
        ["400"] = "Parâmetro ou arquivo inválido",
        ["401"] = "Sem token, ou com um token inválido",
        ["403"] = "O token não tem o escopo deste endpoint",
        ["404"] = "Documento não encontrado",
        ["409"] = "Já existe outro XML com a mesma chave de acesso, ou o documento foi excluído",
        ["410"] = "Documento excluído",
        ["412"] = "O If-Match não é a versão atual do documento",
        ["413"] = "O arquivo passa de 1 MB",
        ["422"] = "O arquivo não é uma NF-e, um CT-e ou uma NFS-e válidos",
        ["428"] = "Falta o cabeçalho If-Match",
        ["429"] = "Passou do limite de envios por minuto. O Retry-After diz quando enviar de novo",
    };

    public static IServiceCollection AddDefaultOpenApi(this IServiceCollection services) =>
        services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
        {
            document.Info.Title = "FiscalDocuments API";
            document.Info.Description = "Recebe XMLs de NF-e, CT-e e NFS-e, consulta, altera e exclui os documentos e mostra o resumo diário.";

            // Todos os endpoints pedem o token (ADR 11). Na tela do Scalar, o token vai em Authentication
            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Token JWT com os escopos documents:read, documents:write ou documents:delete",
            };
            document.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", document)] = [] }];

            return Task.CompletedTask;
        })
        .AddOperationTransformer((operation, context, _) =>
        {
            operation.Responses ??= [];

            // O 401 e o 403 saem da autenticação, sem corpo, antes de chegar ao endpoint
            if (context.Description.ActionDescriptor.EndpointMetadata.OfType<IAuthorizeData>().Any())
            {
                operation.Responses.TryAdd("401", new OpenApiResponse());
                operation.Responses.TryAdd("403", new OpenApiResponse());
            }

            // O ASP.NET descreve cada resposta pelo nome do status em inglês
            foreach (var (status, response) in operation.Responses)
            {
                if (response is OpenApiResponse openApiResponse && ResponseDescriptions.TryGetValue(status, out var description))
                {
                    openApiResponse.Description = description;
                }
            }

            return Task.CompletedTask;
        })
        .AddSchemaTransformer((schema, context, _) =>
        {
            if (context.JsonTypeInfo.Type == typeof(IFormFile))
            {
                schema.Description = "XML da NF-e, do CT-e ou da NFS-e, com até 1 MB";
            }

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
