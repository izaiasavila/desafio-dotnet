using FiscalDocuments.Application.Commands;
using FiscalDocuments.Application.Documents;

using MediatR;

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

    public static async Task<Results<Created<UploadDocumentResult>, ProblemHttpResult>> Upload(
        IFormFile file,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        if (file.Length == 0)
        {
            return TypedResults.Problem("O arquivo está vazio", statusCode: StatusCodes.Status400BadRequest);
        }

        if (file.Length > MaxFileSize)
        {
            return TypedResults.Problem("O arquivo passa de 1 MB", statusCode: StatusCodes.Status413PayloadTooLarge);
        }

        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, cancellationToken);

        try
        {
            var result = await mediator.Send(new UploadDocumentCommand(buffer.ToArray()), cancellationToken);
            return TypedResults.Created($"/api/documents/{result.Id}", result);
        }
        catch (InvalidDocumentException ex)
        {
            return TypedResults.Problem(ex.Message, statusCode: StatusCodes.Status422UnprocessableEntity);
        }
    }
}
