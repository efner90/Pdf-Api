using BackgroundWorker.Consumers;
using BackgroundWorker.Data;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", Serilog.Events.LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Application", "BackgroundWorker")
    .WriteTo.Console(
        outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}")
    .WriteTo.Seq("http://seq:5342",
        apiKey: null,
        batchPostingLimit: 100,
        period: TimeSpan.FromSeconds(2))
    .CreateLogger();

try
{
    Log.Information("Запуск BackgroundWorker...");
    var builder = Host.CreateDefaultBuilder(args);

    builder.ConfigureServices((hostContext, services) =>
    {
        //Регистрируем EF Core + PostgreSQL
        services.AddDbContext<AppDbContext>(options =>
            //options.UseNpgsql(hostContext.Configuration.GetConnectionString("DefaultConnection")));
            options.UseNpgsql("Host=localhost;Port=5432;Database=pdfdb;Username=postgres;Password=postgres"));

        //Настраиваем MassTransit + RabbitMQ
        services.AddMassTransit(x =>
        {
            // Регистрируем консьюмер (обработчик сообщений)
            x.AddConsumer<PdfProcessingConsumer>();

            x.UsingRabbitMq((context, cfg) =>
            {
                var host = hostContext.Configuration["RabbitMQ:Host"] ?? "localhost";
                cfg.Host(host, h =>
                {
                    h.Username(hostContext.Configuration["RabbitMQ:Username"] ?? "guest");
                    h.Password(hostContext.Configuration["RabbitMQ:Password"] ?? "guest");
                });

                //Привязываем консьюмер к очереди "pdf-processing"
                //Если очереди нет — RabbitMQ создаст её автоматически
                cfg.ReceiveEndpoint("pdf-processing", e =>
                {
                    e.ConfigureConsumer<PdfProcessingConsumer>(context);
                });
            });
        });

    });

    var host = builder.Build();


    using (var scope = host.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.EnsureCreated();
    }
    Log.Information("BackgroundWorker запущен, слушаю очередь...");
    host.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "BackgroundWorker не смог запуститься");
}
finally
{
    Log.CloseAndFlush();
}