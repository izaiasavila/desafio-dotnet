using System.Text;

using FiscalDocuments.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using RabbitMQ.Client;

namespace FiscalDocuments.Infrastructure.Messaging;

public sealed class OutboxPublisher(
    IServiceScopeFactory scopes,
    ConnectionFactory connectionFactory,
    TimeProvider clock,
    ILogger<OutboxPublisher> logger) : BackgroundService
{
    public const string Exchange = "document-events";

    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(2);

    private IConnection? _connection;
    private IChannel? _channel;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, clock);

        do
        {
            try
            {
                await PublishPendingAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                // Com o broker ou o banco fora do ar, os eventos pendentes esperam o próximo ciclo
                logger.LogWarning(ex, "Não foi possível publicar o outbox");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task PublishPendingAsync(CancellationToken cancellationToken)
    {
        using var scope = scopes.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<FiscalDocumentsContext>();

        var pending = await context.OutboxMessages
            .Where(m => m.SentAt == null)
            .OrderBy(m => m.OccurredAt)
            .Take(100)
            .ToListAsync(cancellationToken);

        if (pending.Count == 0)
        {
            return;
        }

        var channel = await GetChannelAsync(cancellationToken);

        foreach (var message in pending)
        {
            var properties = new BasicProperties
            {
                MessageId = message.Id.ToString(),
                Type = message.Type,
                ContentType = "application/json",
                Persistent = true,
            };

            // Só retorna depois do ack do broker. Com mandatory, sem fila ligada o broker devolve a mensagem,
            // o publish lança exceção e o evento continua pendente até o consumidor criar a fila
            await channel.BasicPublishAsync(
                Exchange, message.Type, mandatory: true, properties, Encoding.UTF8.GetBytes(message.Payload), cancellationToken);

            message.SentAt = clock.GetUtcNow();
            await context.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Evento {Type} {MessageId} publicado", message.Type, message.Id);
        }
    }

    // A conexão se refaz sozinha se o broker cair depois de conectar (recuperação automática do cliente)
    private async Task<IChannel> GetChannelAsync(CancellationToken cancellationToken)
    {
        if (_channel is { IsOpen: true })
        {
            return _channel;
        }

        _channel?.Dispose();
        _connection ??= await connectionFactory.CreateConnectionAsync(cancellationToken);
        _channel = await _connection.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
            cancellationToken);
        await _channel.ExchangeDeclareAsync(Exchange, ExchangeType.Direct, durable: true, cancellationToken: cancellationToken);

        return _channel;
    }

    public override void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
        base.Dispose();
    }
}
