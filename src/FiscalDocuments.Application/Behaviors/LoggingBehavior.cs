using MediatR;

using Microsoft.Extensions.Logging;

namespace FiscalDocuments.Application.Behaviors;

public sealed class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        // Só o nome: o comando carrega o XML, que tem CNPJ, CPF e valores
        var name = typeof(TRequest).Name;

        logger.LogInformation("Executando {Command}", name);
        var response = await next(cancellationToken);
        logger.LogInformation("{Command} concluído", name);

        return response;
    }
}
