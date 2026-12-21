
using System.Globalization;
using System.Text;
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
    private const string RetryHeader = "x-retry-count";

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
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
                out var port) ? port : 5672,
            UserName = configuration["RABBITMQ_USER"] ?? "rabbitlab",
            Password = password,
            AutomaticRecoveryEnabled = true
        };

        try
        {
            await using var connection =
                await factory.CreateConnectionAsync(stoppingToken);

            await using var consumerChannel =
                await connection.CreateChannelAsync(
                    cancellationToken: stoppingToken);

            await using var publisherChannel =
                await connection.CreateChannelAsync(
                    options: new CreateChannelOptions(
                        publisherConfirmationsEnabled: true,
                        publisherConfirmationTrackingEnabled: true),
                    cancellationToken: stoppingToken);

            await RabbitMqTopology.DeclareAsync(
                consumerChannel,
                stoppingToken);

            await consumerChannel.BasicQosAsync(
                prefetchSize: 0,
                prefetchCount: 1,
                global: false,
                cancellationToken: stoppingToken);

            var consumer =
                new AsyncEventingBasicConsumer(consumerChannel);

            consumer.ReceivedAsync += async (_, eventArgs) =>
            {
                try
                {
                    QueueStatusEvent? queueStatus;

                    try
                    {
                        queueStatus =
                            JsonSerializer.Deserialize<QueueStatusEvent>(
                                eventArgs.Body.Span);
                    }
                    catch (JsonException ex)
                    {
                        logger.LogWarning(
                            ex,
                            "Thông điệp JSON không hợp lệ.");

                        await PublishToDlqAsync(
                            publisherChannel,
                            eventArgs,
                            stoppingToken);

                        await consumerChannel.BasicAckAsync(
                            eventArgs.DeliveryTag,
                            multiple: false,
                            cancellationToken: stoppingToken);

                        return;
                    }

                    if (!IsValid(queueStatus))
                    {
                        logger.LogWarning(
                            "Sự kiện cập nhật hàng đợi không hợp lệ.");

                        await PublishToDlqAsync(
                            publisherChannel,
                            eventArgs,
                            stoppingToken);

                        await consumerChannel.BasicAckAsync(
                            eventArgs.DeliveryTag,
                            multiple: false,
                            cancellationToken: stoppingToken);

                        return;
                    }

                    var date = DateOnly.ParseExact(
                        queueStatus!.Date,
                        "yyyy-MM-dd",
                        CultureInfo.InvariantCulture);

                    var groupName =
                        $"queue:doctor:{queueStatus.DoctorId}:date:" +
                        date.ToString(
                            "yyyy-MM-dd",
                            CultureInfo.InvariantCulture);

                    await hubContext.Clients
                        .Group(groupName)
                        .SendAsync(
                            "QueueStatusChanged",
                            queueStatus,
                            stoppingToken);

                    logger.LogInformation(
                        "Đã gửi cập nhật hàng đợi bác sĩ {DoctorId}, ngày {Date}.",
                        queueStatus.DoctorId,
                        queueStatus.Date);

                    await consumerChannel.BasicAckAsync(
                        eventArgs.DeliveryTag,
                        multiple: false,
                        cancellationToken: stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    // Không ACK khi ứng dụng đang dừng.
                }
                catch (Exception ex)
                {
                    logger.LogError(
                        ex,
                        "Lỗi xử lý sự kiện cập nhật hàng đợi.");

                    try
                    {
                        var retryCount = GetRetryCount(
                            eventArgs.BasicProperties.Headers);

                        if (retryCount < RabbitMqTopology.MaxRetries)
                        {
                            await PublishToRetryAsync(
                                publisherChannel,
                                eventArgs,
                                retryCount + 1,
                                stoppingToken);

                            logger.LogWarning(
                                "Đã chuyển sự kiện sang retry lần {RetryCount}.",
                                retryCount + 1);
                        }
                        else
                        {
                            await PublishToDlqAsync(
                                publisherChannel,
                                eventArgs,
                                stoppingToken);

                            logger.LogError(
                                "Sự kiện vượt quá giới hạn retry, đã chuyển DLQ.");
                        }

                        await consumerChannel.BasicAckAsync(
                            eventArgs.DeliveryTag,
                            multiple: false,
                            cancellationToken: stoppingToken);
                    }
                    catch (Exception publishException)
                    {
                        logger.LogError(
                            publishException,
                            "Không thể chuyển sự kiện sang retry/DLQ. NACK để đưa lại thông điệp.");

                        await consumerChannel.BasicNackAsync(
                            eventArgs.DeliveryTag,
                            multiple: false,
                            requeue: true,
                            cancellationToken: stoppingToken);
                    }
                }
            };

            await consumerChannel.BasicConsumeAsync(
                queue: RabbitMqTopology.QueueName,
                autoAck: false,
                consumer: consumer,
                cancellationToken: stoppingToken);

            logger.LogInformation(
                "Notification.Service đã kết nối RabbitMQ và đang chờ sự kiện.");

            await Task.Delay(
                Timeout.Infinite,
                stoppingToken);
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

    private static bool IsValid(QueueStatusEvent? queueStatus)
    {
        return queueStatus is not null
            && queueStatus.DoctorId >= 1
            && queueStatus.DoctorId <= 3
            && !string.IsNullOrWhiteSpace(queueStatus.Date)
            && DateOnly.TryParseExact(
                queueStatus.Date,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out _);
    }

    private static int GetRetryCount(
        IDictionary<string, object?>? headers)
    {
        if (headers is null ||
            !headers.TryGetValue(RetryHeader, out var value))
        {
            return 0;
        }

        return value switch
        {
            int number => number,
            long number => (int)number,
            byte number => number,
            byte[] bytes when int.TryParse(
                Encoding.UTF8.GetString(bytes),
                out var number) => number,
            _ => 0
        };
    }

    private static BasicProperties CreateProperties(
        BasicDeliverEventArgs eventArgs,
        int retryCount)
    {
        var headers = eventArgs.BasicProperties.Headers is null
            ? new Dictionary<string, object?>()
            : new Dictionary<string, object?>(
                eventArgs.BasicProperties.Headers);

        headers[RetryHeader] = retryCount;

        return new BasicProperties
        {
            ContentType = eventArgs.BasicProperties.ContentType,
            DeliveryMode = DeliveryModes.Persistent,
            Headers = headers
        };
    }

    private static async Task PublishToRetryAsync(
        IChannel channel,
        BasicDeliverEventArgs eventArgs,
        int retryCount,
        CancellationToken cancellationToken)
    {
        var properties = CreateProperties(eventArgs, retryCount);

        await channel.BasicPublishAsync(
            exchange: "",
            routingKey: RabbitMqTopology.RetryQueue,
            mandatory: true,
            basicProperties: properties,
            body: eventArgs.Body,
            cancellationToken: cancellationToken);
    }

    private static async Task PublishToDlqAsync(
        IChannel channel,
        BasicDeliverEventArgs eventArgs,
        CancellationToken cancellationToken)
    {
        var properties = CreateProperties(
            eventArgs,
            GetRetryCount(eventArgs.BasicProperties.Headers));

        await channel.BasicPublishAsync(
            exchange: "",
            routingKey: RabbitMqTopology.Dlq,
            mandatory: true,
            basicProperties: properties,
            body: eventArgs.Body,
            cancellationToken: cancellationToken);
    }
}
