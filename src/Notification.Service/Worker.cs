
using System.Text.Json;
using Notification.Service.Hubs;
using Notification.Service.Models;
using Microsoft.AspNetCore.SignalR;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Notification.Service;

public class Worker(
    ILogger<Worker> logger,
    IConfiguration configuration,
    IHubContext<QueueHub> hubContext) : BackgroundService
{
    private const string QueueName = "queue-status-updated";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var password = configuration["RABBITMQ_PASSWORD"];

        if (string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException(
                "Chưa cấu hình RABBITMQ_PASSWORD.");

        var factory = new ConnectionFactory
        {
            HostName = configuration["RABBITMQ_HOST"] ?? "127.0.0.1",
            Port = int.TryParse(configuration["RABBITMQ_PORT"], out var port)
                ? port
                : 5672,
            UserName = configuration["RABBITMQ_USER"] ?? "clinicqueue",
            Password = password,
            AutomaticRecoveryEnabled = true
        };

        try
        {
            await using var connection =
                await factory.CreateConnectionAsync(stoppingToken);

            await using var channel =
                await connection.CreateChannelAsync(
                    cancellationToken: stoppingToken);

            await channel.QueueDeclareAsync(
                queue: QueueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null,
                cancellationToken: stoppingToken);

            await channel.BasicQosAsync(
                prefetchSize: 0,
                prefetchCount: 1,
                global: false,
                cancellationToken: stoppingToken);

            logger.LogInformation(
                "Notification.Service đã kết nối RabbitMQ.");

            var consumer = new AsyncEventingBasicConsumer(channel);

            consumer.ReceivedAsync += async (_, eventArgs) =>
            {
                try
                {
                    var queueStatus =
                        JsonSerializer.Deserialize<QueueStatusEvent>(
                            eventArgs.Body.Span);

                    if (queueStatus is null ||
                        queueStatus.DoctorId < 1 ||
                        queueStatus.DoctorId > 3)
                    {
                        throw new InvalidOperationException(
                            "Sự kiện cập nhật hàng đợi không hợp lệ.");
                    }

                    await hubContext.Clients
                        .Group($"queue:doctor:{queueStatus.DoctorId}")
                        .SendAsync(
                            "QueueStatusChanged",
                            queueStatus,
                            stoppingToken);

                    logger.LogInformation(
                        "Đã gửi cập nhật hàng đợi bác sĩ {DoctorId}.",
                        queueStatus.DoctorId);

                    await channel.BasicAckAsync(
                        eventArgs.DeliveryTag,
                        multiple: false,
                        cancellationToken: stoppingToken);
                }
                catch (Exception ex)
                {
                    logger.LogError(
                        ex,
                        "Lỗi xử lý sự kiện cập nhật hàng đợi.");

                    await channel.BasicNackAsync(
                        eventArgs.DeliveryTag,
                        multiple: false,
                        requeue: true,
                        cancellationToken: stoppingToken);
                }
            };

            await channel.BasicConsumeAsync(
                queue: QueueName,
                autoAck: false,
                consumer: consumer,
                cancellationToken: stoppingToken);

            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation(
                "Notification.Service đang dừng.");
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Lỗi hoạt động Notification.Service.");

            throw;
        }
    }
}
