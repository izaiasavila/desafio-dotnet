using FiscalDocuments.Application.Commands;
using FiscalDocuments.Application.Documents;
using FiscalDocuments.Application.Queries;
using FiscalDocuments.Domain.Documents;

using MediatR;

using Microsoft.AspNetCore.Http.HttpResults;

namespace FiscalDocuments.Api.Apis;

public static class DocumentsApi
{
    private const long MaxFileSize = 1024 * 1024;
    private const int MaxPageSize = 100;

    public static RouteGroupBuilder MapDocumentsApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("api/documents");

        // Chamado por sistemas, não por formulário de navegador
        api.MapPost("/", Upload).DisableAntiforgery().RequireAuthorization(Scopes.Write);
        api.MapGet("/", List).RequireAuthorization(Scopes.Read);
        api.MapGet("/{id:guid}", Get).RequireAuthorization(Scopes.Read);
        api.MapDelete("/{id:guid}", Delete).RequireAuthorization(Scopes.Delete);

        return api;
    }

    public static async Task<Results<Ok<DocumentDetails>, ProblemHttpResult>> Get(
        Guid id,
        IMediator mediator,
        HttpResponse response,
        CancellationToken cancellationToken)
    {
        var document = await mediator.Send(new GetDocumentQuery(id), cancellationToken);

        if (document is null)
        {
            return TypedResults.Problem("Documento não encontrado", statusCode: StatusCodes.Status404NotFound);
        }

        if (document.DeletedAt is not null)
        {
            return TypedResults.Problem("Documento excluído", statusCode: StatusCodes.Status410Gone);
        }

        // A versão que a atualização vai pedir no If-Match (ADR 12)
        response.Headers.ETag = $"\"{document.Version}\"";
        return TypedResults.Ok(document);
    }

    public static async Task<Results<NoContent, ProblemHttpResult>> Delete(Guid id, IMediator mediator, CancellationToken cancellationToken)
    {
        if (!await mediator.Send(new DeleteDocumentCommand(id), cancellationToken))
        {
            return TypedResults.Problem("Documento não encontrado", statusCode: StatusCodes.Status404NotFound);
        }

        return TypedResults.NoContent();
    }

    public static async Task<Results<Ok<DocumentPage>, ProblemHttpResult>> List(
        [AsParameters] ListDocumentsRequest request,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        if (request.Page < 1 || request.PageSize is < 1 or > MaxPageSize)
        {
            return TypedResults.Problem($"page começa em 1 e pageSize vai de 1 a {MaxPageSize}", statusCode: StatusCodes.Status400BadRequest);
        }

        if (request.IssuedFrom > request.IssuedTo)
        {
            return TypedResults.Problem("issuedFrom não pode ser depois de issuedTo", statusCode: StatusCodes.Status400BadRequest);
        }

        var filter = new DocumentFilter(
            request.Type,
            request.IssuedFrom,
            request.IssuedTo,
            request.IssuerCpfCnpj is null ? null : CpfCnpj.Normalize(request.IssuerCpfCnpj),
            request.IssuerUf?.ToUpperInvariant(),
            request.RecipientCpfCnpj is null ? null : CpfCnpj.Normalize(request.RecipientCpfCnpj));

        return TypedResults.Ok(await mediator.Send(new ListDocumentsQuery(filter, request.Page, request.PageSize), cancellationToken));
    }

    public static async Task<Results<Created<UploadDocumentResult>, Ok<UploadDocumentResult>, ProblemHttpResult>> Upload(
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

            if (result.Created)
            {
                return TypedResults.Created($"/api/documents/{result.Id}", result);
            }

            return TypedResults.Ok(result);
        }
        catch (InvalidDocumentException ex)
        {
            return TypedResults.Problem(ex.Message, statusCode: StatusCodes.Status422UnprocessableEntity);
        }
        catch (DocumentConflictException ex)
        {
            return TypedResults.Problem(ex.Message, statusCode: StatusCodes.Status409Conflict);
        }
    }
}
