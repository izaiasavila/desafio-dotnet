using System.ComponentModel;
using System.Security.Claims;

using FiscalDocuments.Application.Commands;
using FiscalDocuments.Application.Documents;
using FiscalDocuments.Application.Queries;
using FiscalDocuments.Domain.Documents;
using FiscalDocuments.Domain.SeedWork;

using MediatR;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace FiscalDocuments.Api.Apis;

public static class DocumentsApi
{
    public const string UploadRateLimit = "upload";

    private const long MaxFileSize = 1024 * 1024;
    private const int MaxPageSize = 100;

    public static RouteGroupBuilder MapDocumentsApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("api/documents").WithTags("Documentos");

        // Chamado por sistemas, não por formulário de navegador
        api.MapPost("/", Upload)
            .DisableAntiforgery()
            .RequireAuthorization(Scopes.Write)
            .RequireRateLimiting(UploadRateLimit)
            .WithName("UploadDocument")
            .WithSummary("Envia um XML")
            .WithDescription("Recebe um XML de NF-e, CT-e ou NFS-e de até 1 MB. O mesmo XML enviado de novo responde 200 com o mesmo id, e outro XML com a mesma chave de acesso responde 409. Escopo: documents:write")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .Produces(StatusCodes.Status429TooManyRequests);

        api.MapGet("/", List)
            .RequireAuthorization(Scopes.Read)
            .WithName("ListDocuments")
            .WithSummary("Lista os documentos")
            .WithDescription("Do mais recente para o mais antigo, em páginas. O CPF aparece mascarado. Escopo: documents:read")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        api.MapGet("/{id:guid}", Get)
            .RequireAuthorization(Scopes.Read)
            .WithName("GetDocument")
            .WithSummary("Detalha um documento")
            .WithDescription("Devolve no cabeçalho ETag a versão do documento, que a alteração pede no If-Match. Escopo: documents:read")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status410Gone);

        api.MapGet("/{id:guid}/xml", GetXml)
            .RequireAuthorization(Scopes.Read)
            .WithName("GetDocumentXml")
            .WithSummary("Baixa o XML de um documento")
            .WithDescription("Devolve o XML enviado, decifrado, como arquivo <chave de acesso>.xml. Escopo: documents:read")
            .Produces(StatusCodes.Status200OK, contentType: "application/xml")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status410Gone);

        api.MapDelete("/{id:guid}", Delete)
            .RequireAuthorization(Scopes.Delete)
            .WithName("DeleteDocument")
            .WithSummary("Exclui um documento")
            .WithDescription("O documento sai das consultas, mas a linha fica guardada. Excluir de novo responde 204. Escopo: documents:delete")
            .ProducesProblem(StatusCodes.Status404NotFound);

        api.MapPatch("/{id:guid}", UpdateStatus)
            .RequireAuthorization(Scopes.Write)
            .WithName("UpdateDocumentStatus")
            .WithSummary("Altera o status de um documento")
            .WithDescription("Só o status muda, de Received para Checked. O If-Match leva o ETag do detalhe. Escopo: documents:write")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status410Gone)
            .ProducesProblem(StatusCodes.Status412PreconditionFailed)
            .ProducesProblem(StatusCodes.Status428PreconditionRequired);

        return api;
    }

    public static async Task<Results<Ok<DocumentDetails>, ProblemHttpResult>> Get(
        [Description("Id do documento")] Guid id,
        IMediator mediator,
        ClaimsPrincipal user,
        HttpResponse response,
        CancellationToken cancellationToken)
    {
        var document = await mediator.Send(new GetDocumentQuery(id, user.FindFirst("sub")?.Value), cancellationToken);

        if (document is null)
        {
            return TypedResults.Problem("Documento não encontrado", statusCode: StatusCodes.Status404NotFound);
        }

        if (document.DeletedAt is not null)
        {
            return TypedResults.Problem("Documento excluído", statusCode: StatusCodes.Status410Gone);
        }

        // A versão que a atualização vai pedir no If-Match (ADR 12)
        response.Headers.ETag = ETag(document.Version);
        return TypedResults.Ok(document);
    }

    public static async Task<Results<FileContentHttpResult, ProblemHttpResult>> GetXml(
        [Description("Id do documento")] Guid id,
        IMediator mediator,
        ClaimsPrincipal user,
        CancellationToken cancellationToken)
    {
        var xml = await mediator.Send(new GetDocumentXmlQuery(id, user.FindFirst("sub")?.Value), cancellationToken);

        if (xml is null)
        {
            return TypedResults.Problem("Documento não encontrado", statusCode: StatusCodes.Status404NotFound);
        }

        if (xml.DeletedAt is not null)
        {
            return TypedResults.Problem("Documento excluído", statusCode: StatusCodes.Status410Gone);
        }

        return TypedResults.File(xml.Content, "application/xml", $"{xml.AccessKey}.xml");
    }

    // Só o status muda (ADR 12). O If-Match leva o ETag do detalhe, e uma versão antiga responde 412
    public static async Task<Results<NoContent, ProblemHttpResult>> UpdateStatus(
        [Description("Id do documento")] Guid id,
        UpdateDocumentRequest body,
        [FromHeader(Name = "If-Match"), Description("ETag devolvido pelo detalhe")] string? ifMatch,
        IMediator mediator,
        HttpResponse response,
        CancellationToken cancellationToken)
    {
        if (ifMatch is null)
        {
            return TypedResults.Problem("Envie o cabeçalho If-Match com o ETag do detalhe", statusCode: StatusCodes.Status428PreconditionRequired);
        }

        if (!uint.TryParse(ifMatch.Trim('"'), out var version))
        {
            return TypedResults.Problem("If-Match não é um ETag deste documento", statusCode: StatusCodes.Status412PreconditionFailed);
        }

        try
        {
            var newVersion = await mediator.Send(new UpdateDocumentStatusCommand(id, body.Status, version), cancellationToken);

            if (newVersion is null)
            {
                return TypedResults.Problem("Documento não encontrado", statusCode: StatusCodes.Status404NotFound);
            }

            response.Headers.ETag = ETag(newVersion.Value);
            return TypedResults.NoContent();
        }
        catch (DocumentDeletedException ex)
        {
            return TypedResults.Problem(ex.Message, statusCode: StatusCodes.Status410Gone);
        }
        catch (ConcurrencyException)
        {
            return TypedResults.Problem("O documento mudou depois de lido; leia de novo e repita", statusCode: StatusCodes.Status412PreconditionFailed);
        }
    }

    public static async Task<Results<NoContent, ProblemHttpResult>> Delete([Description("Id do documento")] Guid id, IMediator mediator, CancellationToken cancellationToken)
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

    private static string ETag(uint version) => $"\"{version}\"";
}
