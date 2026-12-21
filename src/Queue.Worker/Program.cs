
    using ClinicQueue.Persistence;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.Configuration;
    using Queue.Worker;

    var builder = Host.CreateApplicationBuilder(args);

    // Nạp User Secrets khi chạy môi trường Development
    if (builder.Environment.IsDevelopment())
    {
        builder.Configuration.AddUserSecrets<Program>(
            optional: true,
            reloadOnChange: true);
    }

    // Lấy PostgreSQL connection string
    var connectionString = builder.Configuration
        .GetConnectionString("ClinicQueueDb");

    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException(
            "Chưa cấu hình ConnectionStrings:ClinicQueueDb.");
    }

    // Đăng ký PostgreSQL DbContext
    builder.Services.AddDbContext<ClinicQueueDbContext>(options =>
        options.UseNpgsql(connectionString));

    // Đăng ký Queue Worker
    builder.Services.AddHostedService<Worker>();

    var host = builder.Build();

    host.Run();
