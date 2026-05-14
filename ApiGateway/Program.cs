using System;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using ApiGateway;
using Serilog;


Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", Serilog.Events.LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Application", "ApiGateway")
    .WriteTo.Console(
        outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}")
    .WriteTo.Seq("http://seq:5342",
        apiKey: null,
        batchPostingLimit: 100,
        period: TimeSpan.FromSeconds(2))
    .CreateLogger();
Serilog.Debugging.SelfLog.Enable(msg => Console.WriteLine($"[SERILOG-ERROR] {msg}"));
Log.Information("Запуск ApiGateway...");
try
{
    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog();

    //контролёры для реста
    builder.Services.AddControllers();

    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

    //транзит для раббита
    builder.Services.AddMassTransit(x =>
    {
        x.UsingRabbitMq((context, cfg) =>
        {
            // Читаем настройки из appsettings.json
            var host = builder.Configuration["RabbitMQ:Host"] ?? "localhost";
            cfg.Host(host, h =>
            {
                h.Username(builder.Configuration["RabbitMQ:Username"] ?? "guest");
                h.Password(builder.Configuration["RabbitMQ:Password"] ?? "guest");
            });
            //временно указыаваем ендпоинт
            EndpointConvention.Map<Shared.Messages.PdfProcessingMessage>(new Uri($"queue:pdf-processing"));
        });
    });

    // Add services to the container.
    // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
    // builder.Services.AddEndpointsApiExplorer();
    // builder.Services.AddSwaggerGen();

    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen();

    var app = builder.Build();

    // Configure the HTTP request pipeline.
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    app.UseHttpsRedirection();
    app.UseAuthorization();
    app.MapControllers();

    //зародыш миграций
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.EnsureCreated(); // Создаёт БД и таблицы, если их нет
    }

    Log.Information("ApiGateway запущен на порту 5072");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "ApiGateway не смог запуститься");
}
finally
{
    Log.CloseAndFlush();
}