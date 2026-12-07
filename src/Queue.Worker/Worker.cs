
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
    private const string RequestQueue = "queue-number-requests";
    private const string StatusQueue = "queue-status-updated";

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
                configuration["RABBITMQ_PORT"], out var port)
                ? port
                : 5672,
            UserName = configuration["RABBITMQ_USER"] ?? "clinicqueue",
            Password = password
        };

        await using var connection =
            await factory.CreateConnectionAsync(stoppingToken);

        await using var channel =
            await connection.CreateChannelAsync(
                cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(
            queue: RequestQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(
            queue: StatusQueue,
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

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (_, eventArgs) =>
        {
            try
            {
                var request = JsonSerializer.Deserialize<QueueNumberRequested>(
                    eventArgs.Body.ToArray());

                if (request is null)
                {
                    await channel.BasicAckAsync(
                        eventArgs.DeliveryTag,
                        multiple: false,
                        cancellationToken: stoppingToken);

                    return;
                }

                await ProcessAppointmentAsync(
                    request.AppointmentId,
                    channel,
                    eventArgs.DeliveryTag,
                    stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Lỗi xử lý yêu cầu cấp số thứ tự.");

                await channel.BasicNackAsync(
                    eventArgs.DeliveryTag,
                    multiple: false,
                    requeue: true,
                    cancellationToken: stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(
            queue: RequestQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation(
            "Queue.Worker đã kết nối RabbitMQ và đang chờ yêu cầu.");

        await Task.Delay(
            Timeout.Infinite,
            stoppingToken);
    }

    private async Task ProcessAppointmentAsync(
        int appointmentId,
        IChannel channel,
        ulong deliveryTag,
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

            await channel.BasicAckAsync(
                deliveryTag,
                multiple: false,
                cancellationToken: cancellationToken);

            return;
        }

        if (appointment.Status != "Pending")
        {
            await channel.BasicAckAsync(
                deliveryTag,
                multiple: false,
                cancellationToken: cancellationToken);

            return;
        }

        var date = appointment.AppointmentDate.Date;
        var nextDate = date.AddDays(1);

        if (appointment.QueueNumber is null)
        {
            // Lấy số thứ tự lớn nhất hiện tại.
            // Không sử dụng DefaultIfEmpty(0) để tránh lỗi dịch LINQ.
            var maxQueueNumber = await db.Appointments
                .Where(a =>
                    a.DoctorId == appointment.DoctorId &&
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
                a.DoctorId == appointment.DoctorId &&
                a.AppointmentDate >= date &&
                a.AppointmentDate < nextDate &&
                a.Status == "Pending",
                cancellationToken);

        var queueStatus = new QueueStatusEvent(
            appointment.DoctorId,
            date.ToString("yyyy-MM-dd"),
            2,
            waitingCount,
            $"Đang phục vụ số 2 - Có {waitingCount} bệnh nhân đang chờ");

        var body = JsonSerializer.SerializeToUtf8Bytes(queueStatus);

        var properties = new BasicProperties
        {
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent
        };

        await channel.BasicPublishAsync(
            exchange: "",
            routingKey: StatusQueue,
            mandatory: false,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken);

        await channel.BasicAckAsync(
            deliveryTag,
            multiple: false,
            cancellationToken: cancellationToken);

        logger.LogInformation(
            "Đã gửi QueueStatusEvent cho bác sĩ {DoctorId}.",
            appointment.DoctorId);
    }
}

public record QueueNumberRequested(int AppointmentId);

public record QueueStatusEvent(
    int DoctorId,
    string Date,
    int CurrentServingNumber,
    int WaitingCount,
    string Status);
