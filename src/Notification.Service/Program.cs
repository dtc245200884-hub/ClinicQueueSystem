using Notification.Service;
using Notification.Service.Hubs;

var builder = WebApplication.CreateBuilder(args);

// 1. Đăng ký SignalR
builder.Services.AddSignalR();

// 2. Đăng ký RabbitMQ Background Worker
builder.Services.AddHostedService<Worker>();

var app = builder.Build();

// 3. Endpoint kiểm tra Notification.Service
app.MapGet("/", () => Results.Ok(new
{
    service = "Notification.Service",
    status = "running"
}));

// 4. SignalR Hub
app.MapHub<QueueHub>("/hubs/queue");

// 5. Khởi chạy
app.Run();