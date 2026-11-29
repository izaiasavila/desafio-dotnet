using FiscalDocuments.Application.Queries;

using MediatR;

namespace FiscalDocuments.Api.Apis;

public static class SummariesApi
{
    public static RouteGroupBuilder MapSummariesApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("api/summaries");

        api.MapGet("/", List).RequireAuthorization(Scopes.Read);

        return api;
    }

    // Sem a data, a API responde 400 antes de chegar aqui
    public static Task<IReadOnlyList<DailySummaryItem>> List(
        DateOnly date,
        string? issuerUf,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        mediator.Send(new ListDailySummariesQuery(date, issuerUf?.ToUpperInvariant()), cancellationToken);
}
