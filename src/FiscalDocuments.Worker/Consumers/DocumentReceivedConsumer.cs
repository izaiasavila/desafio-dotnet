using System.Text.Json;

using FiscalDocuments.Application.Commands;
using FiscalDocuments.Application.IntegrationEvents;
using FiscalDocuments.Infrastructure.Messaging;

using MediatR;

using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;

namespace FiscalDocuments.Worker.Consumers;

public sealed class DocumentReceivedConsumer(
    IServiceScopeFactory scopes,
    ConnectionFactory connectionFactory,
    IConfiguration configuration,
    ILogger<DocumentReceivedConsumer> logger) : BackgroundService
{
    public const string Queue = "daily-summary";
    public const string DeadLetterQueue = "daily-summary.dlq";
    public const string RetryCountHeader = "x-retry-count";

    private static readonly TimeSpan ReconnectDelay = TimeSpan.FromSeconds(5);

    // Os testes usam esperas curtas
    private readonly TimeSpan[] _retryDelays = configuration.GetSection("DailySummary:RetryDelays").Get<TimeSpan[]>()
        ?? [TimeSpan.FromSeconds(10), TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5)];

    private IConnection? _connection;
    private IChannel? _channel;

    public static string RetryQueue(TimeSpan delay) => $"{Queue}.retry.{(int)delay.TotalSeconds}s";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Só a primeira conexão precisa deste laço: depois dela, a reconexão automática do RabbitMQ.Client
        // refaz a conexão, as filas e o consumidor
        while (_connection is null)
        {
            try
            {
                _connection = await connectionFactory.CreateConnectionAsync(stoppingToken);
            }
            catch (BrokerUnreachableException ex)
            {
                logger.LogWarning(ex, "RabbitMQ fora do ar, nova tentativa em {Delay}", ReconnectDelay);
                await Task.Delay(ReconnectDelay, stoppingToken);
            }
        }

        _channel = await _connection.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
            stoppingToken);

        // Exceções que escapam do HandleAsync só aparecem aqui
        _channel.CallbackExceptionAsync += (_, e) =>
        {
            logger.LogError(e.Exception, "Erro no consumidor do resumo");
            return Task.CompletedTask;
        };

        // Durável: com o Worker parado, os eventos esperam na fila
        await _channel.ExchangeDeclareAsync(OutboxPublisher.Exchange, ExchangeType.Direct, durable: true, cancellationToken: stoppingToken);
        await _channel.QueueDeclareAsync(Queue, durable: true, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
        await _channel.QueueBindAsync(Queue, OutboxPublisher.Exchange, nameof(DocumentReceived), cancellationToken: stoppingToken);

        // Ninguém consome as filas de espera: quando o tempo acaba, o RabbitMQ devolve a mensagem para a fila principal
        foreach (var delay in _retryDelays)
        {
            var arguments = new Dictionary<string, object?>
            {
                ["x-message-ttl"] = (int)delay.TotalMilliseconds,
                ["x-dead-letter-exchange"] = "",
                ["x-dead-letter-routing-key"] = Queue,
            };
            await _channel.QueueDeclareAsync(RetryQueue(delay), durable: true, exclusive: false, autoDelete: false, arguments, cancellationToken: stoppingToken);
        }

        await _channel.QueueDeclareAsync(DeadLetterQueue, durable: true, exclusive: false, autoDelete: false, cancellationToken: stoppingToken);
        await _channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 10, global: false, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += HandleAsync;
        await _channel.BasicConsumeAsync(Queue, autoAck: false, consumer, stoppingToken);
    }

    private async Task HandleAsync(object sender, BasicDeliverEventArgs delivery)
    {
        var channel = ((AsyncEventingBasicConsumer)sender).Channel;
        var messageId = delivery.BasicProperties.MessageId;
        var retries = delivery.BasicProperties.Headers?.TryGetValue(RetryCountHeader, out var value) == true && value is int count ? count : 0;

        try
        {
            var received = JsonSerializer.Deserialize<DocumentReceived>(delivery.Body.Span, OutboxMessage.JsonOptions)
                ?? throw new JsonException("A mensagem não tem evento");

            // Liga os logs do mediador e do handler a esta mensagem
            using var logScope = logger.BeginScope("Mensagem {MessageId}", messageId);
            using var scope = scopes.CreateScope();
            await scope.ServiceProvider.GetRequiredService<IMediator>().Send(new AddToDailySummaryCommand(received), delivery.CancellationToken);
        }
        catch (JsonException ex)
        {
            // Tentar de novo não muda o conteúdo
            logger.LogError(ex, "Mensagem {MessageId} ilegível, enviada para a fila de erro", messageId);
            await MoveAsync(channel, delivery, DeadLetterQueue, retries);
        }
        catch (Exception ex) when (retries < _retryDelays.Length)
        {
            var delay = _retryDelays[retries];
            logger.LogWarning(ex, "Falha ao processar a mensagem {MessageId}, nova tentativa em {Delay}", messageId, delay);
            await MoveAsync(channel, delivery, RetryQueue(delay), retries + 1);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Mensagem {MessageId} falhou depois de {Retries} esperas, enviada para a fila de erro", messageId, retries);
            await MoveAsync(channel, delivery, DeadLetterQueue, retries);
        }

        await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
    }

    // Publica na outra fila antes de confirmar a mensagem recebida (ADR 10). Se a publicação falhar, a recebida
    // fica sem confirmação e o RabbitMQ a entrega de novo quando o canal fechar
    private static async Task MoveAsync(IChannel channel, BasicDeliverEventArgs delivery, string queue, int retries)
    {
        var properties = new BasicProperties(delivery.BasicProperties)
        {
            Headers = new Dictionary<string, object?> { [RetryCountHeader] = retries },
        };

        await channel.BasicPublishAsync("", queue, mandatory: true, properties, delivery.Body);
    }

    public override void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
        base.Dispose();
    }
}
