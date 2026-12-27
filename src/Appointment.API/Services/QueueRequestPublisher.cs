
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

namespace Appointment.API.Services;

public class QueueRequestPublisher(IConfiguration configuration)
{
    private const string QueueName = "queue-number-requests";

    public async Task PublishAsync(
        int appointmentId,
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

        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        var message = new QueueNumberRequested(appointmentId);

        var body = JsonSerializer.SerializeToUtf8Bytes(message);

        var properties = new BasicProperties
        {
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent
        };

        try
        {
            await channel.BasicPublishAsync(
                exchange: "",
                routingKey: QueueName,
                mandatory: true,
                basicProperties: properties,
                body: body,
                cancellationToken: cancellationToken);
        }
        catch (PublishException ex) when (ex.IsReturn)
        {
            throw new InvalidOperationException(
                $"RabbitMQ did not route the queue number request to queue '{QueueName}'.",
                ex);
        }
        catch (PublishException ex)
        {
            throw new InvalidOperationException(
                $"RabbitMQ negatively acknowledged the queue number request for queue '{QueueName}'.",
                ex);
        }
    }
}

public record QueueNumberRequested(int AppointmentId);
