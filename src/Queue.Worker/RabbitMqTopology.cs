using RabbitMQ.Client;

namespace Queue.Worker;

public static class RabbitMqTopology
{
    public const string RequestQueue = "queue-number-requests";
    public const string RequestRetryQueue = "queue-number-requests.retry";
    public const string RequestDlq = "queue-number-requests.dlq";

    public const string EventExchange = "clinicqueue.events";
    public const string QueueStatusRoutingKey = "queue.status.updated";

    public const int RetryDelayMilliseconds = 5000;
    public const int MaxRetries = 3;

    public static async Task DeclareAsync(
        IChannel channel,
        CancellationToken cancellationToken)
    {
        // Queue xử lý yêu cầu cấp số.
        await channel.QueueDeclareAsync(
            queue: RequestQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        // Dead Letter Queue của yêu cầu cấp số.
        await channel.QueueDeclareAsync(
            queue: RequestDlq,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        // Retry Queue của yêu cầu cấp số.
        var retryArguments = new Dictionary<string, object?>
        {
            ["x-queue-type"] = "classic",
            ["x-message-ttl"] = RetryDelayMilliseconds,
            ["x-dead-letter-exchange"] = "",
            ["x-dead-letter-routing-key"] = RequestQueue
        };

        await channel.QueueDeclareAsync(
            queue: RequestRetryQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: retryArguments,
            cancellationToken: cancellationToken);

        // Topic Exchange phát sự kiện hệ thống.
        await channel.ExchangeDeclareAsync(
            exchange: EventExchange,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);
    }
}
