
using System.Text.Json;
using RabbitMQ.Client;

namespace Appointment.API.Services;

public class QueueStatusPublisher(IConfiguration configuration)
{
    private const string QueueName = "queue-status-updated";

    public async Task PublishAsync(
        QueueStatusEvent queueStatus,
        CancellationToken cancellationToken = default)
    {
        var password = configuration["RABBITMQ_PASSWORD"];

        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Chưa cấu hình RABBITMQ_PASSWORD.");
        }

        var factory = new ConnectionFactory
        {
            HostName = configuration["RABBITMQ_HOST"] ?? "127.0.0.1",

            Port = int.TryParse(
                configuration["RABBITMQ_PORT"],
                out var port)
                ? port
                : 5672,

            UserName = configuration["RABBITMQ_USER"] ?? "rabbitlab",
            Password = password
        };

        await using var connection =
            await factory.CreateConnectionAsync(cancellationToken);

        await using var channel =
            await connection.CreateChannelAsync(
                cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        var body = JsonSerializer.SerializeToUtf8Bytes(queueStatus);

        var properties = new BasicProperties
        {
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent
        };

        await channel.BasicPublishAsync(
            exchange: "",
            routingKey: QueueName,
            mandatory: false,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken);
    }
}

public record QueueStatusEvent(
    int DoctorId,
    string Date,
    int CurrentServingNumber,
    int WaitingCount,
    string Status);
