
using ClinicQueue.Persistence;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.EntityFrameworkCore;
using QueueManagement.GrpcService.Services;

var builder = WebApplication.CreateBuilder(args);

// PostgreSQL
var connectionString = builder.Configuration
    .GetConnectionString("ClinicQueueDb");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Chưa cấu hình ConnectionStrings:ClinicQueueDb.");
}

builder.Services.AddDbContext<ClinicQueueDbContext>(options =>
    options.UseNpgsql(connectionString));

// gRPC
builder.Services.AddGrpc();

// HTTP/2 cho gRPC
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5234, listenOptions =>
    {
        listenOptions.Protocols = HttpProtocols.Http2;
    });
});

var app = builder.Build();

app.MapGrpcService<QueueManagementGrpcService>();

app.MapGet("/", () => "Queue Management gRPC Server is running.");

app.Run();
