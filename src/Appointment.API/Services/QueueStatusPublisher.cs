
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

namespace Appointment.API.Services;

public class QueueStatusPublisher(IConfiguration configuration)
{
    private const string EventExchange = "clinicqueue.events";
    private const string RoutingKey = "queue.status.updated";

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
                options: new CreateChannelOptions(
                    publisherConfirmationsEnabled: true,
                    publisherConfirmationTrackingEnabled: true),
                cancellationToken: cancellationToken);

        // Khai báo Topic Exchange.
        await channel.ExchangeDeclareAsync(
            exchange: EventExchange,
            type: ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        var body = JsonSerializer.SerializeToUtf8Bytes(queueStatus);

        var properties = new BasicProperties
        {
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent
        };

        // Phát sự kiện qua Topic Exchange.
        try
        {
            await channel.BasicPublishAsync(
                exchange: EventExchange,
                routingKey: RoutingKey,
                mandatory: true,
                basicProperties: properties,
                body: body,
                cancellationToken: cancellationToken);
        }
        catch (PublishException ex) when (ex.IsReturn)
        {
            throw new InvalidOperationException(
                $"RabbitMQ did not route the queue status event to exchange '{EventExchange}' with routing key '{RoutingKey}'.",
                ex);
        }
        catch (PublishException ex)
        {
            throw new InvalidOperationException(
                $"RabbitMQ negatively acknowledged the queue status event for routing key '{RoutingKey}'.",
                ex);
        }
    }
}

public record QueueStatusEvent(
    int DoctorId,
    string Date,
    int CurrentServingNumber,
    int WaitingCount,
    string Status);
