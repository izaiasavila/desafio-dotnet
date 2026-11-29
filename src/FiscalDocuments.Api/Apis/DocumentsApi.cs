using FiscalDocuments.Application.Documents;

using Microsoft.AspNetCore.Http.HttpResults;

namespace FiscalDocuments.Api.Apis;

public static class DocumentsApi
{
    private const long MaxFileSize = 1024 * 1024;

    public static RouteGroupBuilder MapDocumentsApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("api/documents");

        // Chamado por sistemas, não por formulário de navegador
        api.MapPost("/", Upload).DisableAntiforgery();

        return api;
    }

    public static Results<Ok<DocumentHeader>, ProblemHttpResult> Upload(IFormFile file, IDocumentReader reader)
    {
        if (file.Length == 0)
        {
            return TypedResults.Problem("O arquivo está vazio", statusCode: StatusCodes.Status400BadRequest);
        }

        if (file.Length > MaxFileSize)
        {
            return TypedResults.Problem("O arquivo passa de 1 MB", statusCode: StatusCodes.Status413PayloadTooLarge);
        }

        try
        {
            using var stream = file.OpenReadStream();
            return TypedResults.Ok(reader.Read(stream));
        }
        catch (InvalidDocumentException ex)
        {
            return TypedResults.Problem(ex.Message, statusCode: StatusCodes.Status422UnprocessableEntity);
        }
    }
}
