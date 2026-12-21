
using System.Text.Json;
using ClinicQueue.Persistence;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Queue.Worker;

public class Worker(
    IConfiguration configuration,
    IServiceScopeFactory scopeFactory,
    ILogger<Worker> logger) : BackgroundService
{
    private const string StatusQueue = "queue-status-updated";
    private const string RetryHeader = "x-retry-count";

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        var password = configuration["RABBITMQ_PASSWORD"];

        if (string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException(
                "Chưa cấu hình RABBITMQ_PASSWORD.");

        var factory = new ConnectionFactory
        {
            HostName = configuration["RABBITMQ_HOST"] ?? "127.0.0.1",
            Port = int.TryParse(configuration["RABBITMQ_PORT"], out var port)
                ? port : 5672,
            UserName = configuration["RABBITMQ_USER"] ?? "rabbitlab",
            Password = password,
            AutomaticRecoveryEnabled = true
        };

        await using var connection =
            await factory.CreateConnectionAsync(stoppingToken);

        // Channel nhận thông điệp.
        await using var consumerChannel =
            await connection.CreateChannelAsync(
                cancellationToken: stoppingToken);

        // Channel gửi thông điệp, bật publisher confirms.
        await using var publisherChannel =
            await connection.CreateChannelAsync(
                options: new CreateChannelOptions(
                    publisherConfirmationsEnabled: true,
                    publisherConfirmationTrackingEnabled: true),
                cancellationToken: stoppingToken);

        await RabbitMqTopology.DeclareAsync(
            consumerChannel, stoppingToken);

        await consumerChannel.QueueDeclareAsync(
            queue: StatusQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        await consumerChannel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: 1,
            global: false,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(consumerChannel);

        consumer.ReceivedAsync += async (_, args) =>
        {
            try
            {
                QueueNumberRequested? request;

                try
                {
                    request = JsonSerializer.Deserialize<QueueNumberRequested>(
                        args.Body.Span);
                }
                catch (JsonException ex)
                {
                    logger.LogWarning(
                        ex, "Thông điệp JSON không hợp lệ.");

                    await PublishToDlqAsync(
                        publisherChannel, args, stoppingToken);

                    await consumerChannel.BasicAckAsync(
                        args.DeliveryTag, false, stoppingToken);

                    return;
                }

                if (request is null || request.AppointmentId <= 0)
                {
                    logger.LogWarning(
                        "Thông điệp yêu cầu cấp số không hợp lệ.");

                    await PublishToDlqAsync(
                        publisherChannel, args, stoppingToken);

                    await consumerChannel.BasicAckAsync(
                        args.DeliveryTag, false, stoppingToken);

                    return;
                }

                await ProcessAppointmentAsync(
                    request.AppointmentId,
                    publisherChannel,
                    stoppingToken);

                await consumerChannel.BasicAckAsync(
                    args.DeliveryTag, false, stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                // Khi ứng dụng dừng, không ACK thông điệp chưa xử lý xong.
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex, "Lỗi xử lý yêu cầu cấp số thứ tự.");

                try
                {
                    var retryCount = GetRetryCount(args.BasicProperties.Headers);

                    if (retryCount < RabbitMqTopology.MaxRetries)
                    {
                        await PublishToRetryAsync(
                            publisherChannel,
                            args,
                            retryCount + 1,
                            stoppingToken);

                        logger.LogWarning(
                            "Đã chuyển yêu cầu sang retry lần {RetryCount}.",
                            retryCount + 1);
                    }
                    else
                    {
                        await PublishToDlqAsync(
                            publisherChannel, args, stoppingToken);

                        logger.LogError(
                            "Yêu cầu vượt quá giới hạn retry, chuyển DLQ.");
                    }

                    await consumerChannel.BasicAckAsync(
                        args.DeliveryTag, false, stoppingToken);
                }
                catch (Exception publishException)
                {
                    logger.LogError(
                        publishException,
                        "Không thể chuyển thông điệp sang retry/DLQ. NACK để RabbitMQ đưa lại thông điệp.");

                    await consumerChannel.BasicNackAsync(
                        args.DeliveryTag,
                        multiple: false,
                        requeue: true,
                        cancellationToken: stoppingToken);
                }
            }
        };

        await consumerChannel.BasicConsumeAsync(
            queue: RabbitMqTopology.RequestQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation(
            "Queue.Worker đã kết nối RabbitMQ và đang chờ yêu cầu.");

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task PublishToRetryAsync(
        IChannel channel,
        BasicDeliverEventArgs args,
        int retryCount,
        CancellationToken cancellationToken)
    {
        var properties = CreateProperties(args, retryCount);

        await channel.BasicPublishAsync(
            exchange: "",
            routingKey: RabbitMqTopology.RequestRetryQueue,
            mandatory: true,
            basicProperties: properties,
            body: args.Body,
            cancellationToken: cancellationToken);
    }

    private async Task PublishToDlqAsync(
        IChannel channel,
        BasicDeliverEventArgs args,
        CancellationToken cancellationToken)
    {
        var properties = CreateProperties(
            args, GetRetryCount(args.BasicProperties.Headers));

        await channel.BasicPublishAsync(
            exchange: "",
            routingKey: RabbitMqTopology.RequestDlq,
            mandatory: true,
            basicProperties: properties,
            body: args.Body,
            cancellationToken: cancellationToken);
    }

    private static BasicProperties CreateProperties(
        BasicDeliverEventArgs args,
        int retryCount)
    {
        var headers = args.BasicProperties.Headers is null
            ? new Dictionary<string, object?>()
            : new Dictionary<string, object?>(
                args.BasicProperties.Headers);

        headers[RetryHeader] = retryCount;

        return new BasicProperties
        {
            ContentType = args.BasicProperties.ContentType,
            DeliveryMode = DeliveryModes.Persistent,
            Headers = headers
        };
    }

    private static int GetRetryCount(
        IDictionary<string, object?>? headers)
    {
        if (headers is null ||
            !headers.TryGetValue(RetryHeader, out var value))
            return 0;

        return value switch
        {
            int number => number,
            long number => (int)number,
            byte number => number,
            byte[] bytes when int.TryParse(
                System.Text.Encoding.UTF8.GetString(bytes),
                out var number) => number,
            _ => 0
        };
    }

    private async Task ProcessAppointmentAsync(
        int appointmentId,
        IChannel publisherChannel,
        CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();

        var db = scope.ServiceProvider
            .GetRequiredService<ClinicQueueDbContext>();

        var appointment = await db.Appointments
            .FirstOrDefaultAsync(
                a => a.Id == appointmentId,
                cancellationToken);

        if (appointment is null)
        {
            logger.LogWarning(
                "Không tìm thấy lịch hẹn ID {AppointmentId}.",
                appointmentId);

            return;
        }

        var doctorId = appointment.DoctorId;
        var date = appointment.AppointmentDate.Date;
        var nextDate = date.AddDays(1);
        var dateKey = DateOnly.FromDateTime(date).DayNumber;

        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);

        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock({doctorId}, {dateKey})",
            cancellationToken);

        await db.Entry(appointment).ReloadAsync(cancellationToken);

        if (appointment.Status == "Pending" &&
            appointment.QueueNumber is null)
        {
            var maxQueueNumber = await db.Appointments
                .Where(a =>
                    a.DoctorId == doctorId &&
                    a.AppointmentDate >= date &&
                    a.AppointmentDate < nextDate &&
                    a.QueueNumber != null)
                .Select(a => a.QueueNumber)
                .MaxAsync(cancellationToken) ?? 0;

            appointment.QueueNumber = maxQueueNumber + 1;

            await db.SaveChangesAsync(cancellationToken);

            logger.LogInformation(
                "Đã cấp số {QueueNumber} cho lịch hẹn {AppointmentId}.",
                appointment.QueueNumber,
                appointment.Id);
        }

        var waitingCount = await db.Appointments
            .CountAsync(a =>
                a.DoctorId == doctorId &&
                a.AppointmentDate >= date &&
                a.AppointmentDate < nextDate &&
                a.Status == "Pending" &&
                a.QueueNumber != null,
                cancellationToken);

        var currentServingNumber = await db.Appointments
            .Where(a =>
                a.DoctorId == doctorId &&
                a.AppointmentDate >= date &&
                a.AppointmentDate < nextDate &&
                (a.Status == "Called" || a.Status == "InProgress") &&
                a.QueueNumber != null)
            .Select(a => a.QueueNumber)
            .MaxAsync(cancellationToken) ?? 0;

        var status = currentServingNumber > 0
            ? $"Đang phục vụ số {currentServingNumber} - Có {waitingCount} bệnh nhân đang chờ"
            : $"Chưa có bệnh nhân đang được phục vụ - Có {waitingCount} bệnh nhân đang chờ";

        var queueStatus = new QueueStatusEvent(
            doctorId,
            date.ToString("yyyy-MM-dd"),
            currentServingNumber,
            waitingCount,
            status);

        await transaction.CommitAsync(cancellationToken);

        var body = JsonSerializer.SerializeToUtf8Bytes(queueStatus);

        var properties = new BasicProperties
        {
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent
        };

        await publisherChannel.BasicPublishAsync(
            exchange: "",
            routingKey: StatusQueue,
            mandatory: true,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken);

        logger.LogInformation(
            "Đã gửi QueueStatusEvent cho bác sĩ {DoctorId}.",
            doctorId);
    }
}

public record QueueNumberRequested(int AppointmentId);

public record QueueStatusEvent(
    int DoctorId,
    string Date,
    int CurrentServingNumber,
    int WaitingCount,
    string Status);
