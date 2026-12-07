
using ClinicQueue.Persistence;
using Microsoft.EntityFrameworkCore;
using Queue.Worker;

var builder = Host.CreateApplicationBuilder(args);

var connectionString = builder.Configuration
    .GetConnectionString("ClinicQueueDb");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Chưa cấu hình ConnectionStrings:ClinicQueueDb.");
}

builder.Services.AddDbContext<ClinicQueueDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
