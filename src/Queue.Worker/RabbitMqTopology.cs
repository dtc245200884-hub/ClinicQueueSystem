
using RabbitMQ.Client;

namespace Queue.Worker;

public static class RabbitMqTopology
{
    public const string RequestQueue = "queue-number-requests";
    public const string RequestRetryQueue = "queue-number-requests.retry";
    public const string RequestDlq = "queue-number-requests.dlq";

    public const int RetryDelayMilliseconds = 5000;
    public const int MaxRetries = 3;

    public static async Task DeclareAsync(
        IChannel channel,
        CancellationToken cancellationToken)
    {
        // Queue chính: khai báo tương thích với queue đang tồn tại.
        await channel.QueueDeclareAsync(
            queue: RequestQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        // Dead Letter Queue.
        await channel.QueueDeclareAsync(
            queue: RequestDlq,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        // Retry Queue: hết TTL sẽ quay lại queue chính.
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
    }
}
