using System.Text.Json;

using FiscalDocuments.Application.Commands;
using FiscalDocuments.Application.IntegrationEvents;
using FiscalDocuments.Infrastructure.Messaging;

using MediatR;

using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace FiscalDocuments.Worker.Consumers;

public sealed class DocumentReceivedConsumer(
    IServiceScopeFactory scopes,
    ConnectionFactory connectionFactory,
    ILogger<DocumentReceivedConsumer> logger) : BackgroundService
{
    public const string Queue = "daily-summary";

    private IConnection? _connection;
    private IChannel? _channel;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _connection = await connectionFactory.CreateConnectionAsync(stoppingToken);
        _channel = await _connection.CreateChannelAsync(cancellationToken: stoppingToken);

        // Durável: com o Worker parado, os eventos esperam na fila
        await _channel.ExchangeDeclareAsync(OutboxPublisher.Exchange, ExchangeType.Direct, durable: true, cancellationToken: stoppingToken);
        await _channel.QueueDeclareAsync(Queue, durable: true, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
        await _channel.QueueBindAsync(Queue, OutboxPublisher.Exchange, nameof(DocumentReceived), cancellationToken: stoppingToken);
        await _channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 10, global: false, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += HandleAsync;
        await _channel.BasicConsumeAsync(Queue, autoAck: false, consumer, stoppingToken);
    }

    private async Task HandleAsync(object sender, BasicDeliverEventArgs delivery)
    {
        var channel = ((AsyncEventingBasicConsumer)sender).Channel;

        try
        {
            var received = JsonSerializer.Deserialize<DocumentReceived>(delivery.Body.Span, OutboxMessage.JsonOptions)!;

            using var scope = scopes.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IMediator>().Send(new AddToDailySummaryCommand(received), delivery.CancellationToken);

            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
        }
        catch (Exception ex)
        {
            // Volta para a fila; retentativa com espera e fila de erro ficam para a Fase 3
            logger.LogError(ex, "Falha ao processar a mensagem {MessageId}", delivery.BasicProperties.MessageId);
            await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true);
        }
    }

    public override void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
        base.Dispose();
    }
}
