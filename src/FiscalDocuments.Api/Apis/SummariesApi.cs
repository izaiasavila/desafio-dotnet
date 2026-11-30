using System.ComponentModel;

using FiscalDocuments.Application.Queries;

using MediatR;

namespace FiscalDocuments.Api.Apis;

public static class SummariesApi
{
    public static RouteGroupBuilder MapSummariesApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("api/summaries").WithTags("Resumos");

        api.MapGet("/", List)
            .RequireAuthorization(Scopes.Read)
            .WithName("ListDailySummaries")
            .WithSummary("Lista o resumo diário")
            .WithDescription("Uma linha por tipo e UF do emitente, com a quantidade e o valor somado dos documentos emitidos no dia. Escopo: documents:read")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        return api;
    }

    // Sem a data, a API responde 400 antes de chegar aqui
    public static Task<IReadOnlyList<DailySummaryItem>> List(
        [Description("Dia da emissão, no formato aaaa-mm-dd")] DateOnly date,
        [Description("UF do emitente")] string? issuerUf,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        mediator.Send(new ListDailySummariesQuery(date, issuerUf?.ToUpperInvariant()), cancellationToken);
}
