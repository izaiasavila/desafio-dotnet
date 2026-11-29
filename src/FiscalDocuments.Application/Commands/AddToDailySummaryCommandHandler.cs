using FiscalDocuments.Application.Summaries;

using MediatR;

using Microsoft.Extensions.Logging;

namespace FiscalDocuments.Application.Commands;

public sealed class AddToDailySummaryCommandHandler(IDailySummaryRepository summaries, ILogger<AddToDailySummaryCommandHandler> logger)
    : IRequestHandler<AddToDailySummaryCommand>
{
    public async Task Handle(AddToDailySummaryCommand command, CancellationToken cancellationToken)
    {
        var received = command.Event;

        // O dia vem do fuso do documento: um documento emitido às 22h em Recife conta no próprio dia
        var date = DateOnly.FromDateTime(received.IssuedAt.Date);

        var added = await summaries.AddAsync(received.DocumentId, date, received.Type, received.IssuerUf, received.TotalAmount, cancellationToken);

        if (!added)
        {
            logger.LogInformation("Documento {DocumentId} já estava no resumo; evento repetido ignorado", received.DocumentId);
        }
    }
}
