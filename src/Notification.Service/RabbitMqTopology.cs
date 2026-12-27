using RabbitMQ.Client;

namespace Notification.Service;

public static class RabbitMqTopology
{
    public const string EventExchange = "clinicqueue.events";
    public const string QueueStatusRoutingKey = "queue.status.updated";

    public const string QueueName = "queue-status-updated";
    public const string RetryQueue = "queue-status-updated.retry";
    public const string Dlq = "queue-status-updated.dlq";

    public const int RetryDelayMilliseconds = 5000;
    public const int MaxRetries = 3;

    public static async Task DeclareAsync(
        IChannel channel,
        CancellationToken cancellationToken)
    {
        // Khai báo Topic Exchange.
        await channel.ExchangeDeclareAsync(
            exchange: EventExchange,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        // Queue nhận sự kiện.
        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        // Bind queue vào Topic Exchange.
        await channel.QueueBindAsync(
            queue: QueueName,
            exchange: EventExchange,
            routingKey: QueueStatusRoutingKey,
            arguments: null,
            cancellationToken: cancellationToken);

        // Dead Letter Queue.
        await channel.QueueDeclareAsync(
            queue: Dlq,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        // Retry Queue.
        var retryArguments = new Dictionary<string, object?>
        {
            ["x-queue-type"] = "classic",
            ["x-message-ttl"] = RetryDelayMilliseconds,
            ["x-dead-letter-exchange"] = "",
            ["x-dead-letter-routing-key"] = QueueName
        };

        await channel.QueueDeclareAsync(
            queue: RetryQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: retryArguments,
            cancellationToken: cancellationToken);
    }
}
