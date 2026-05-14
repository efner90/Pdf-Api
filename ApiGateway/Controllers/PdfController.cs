using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shared.Models;
using Shared.Messages;
using MassTransit;
using ApiGateway; 

namespace ApiGateway.Controllers;

[ApiController]
[Route("api/[controller]")] // Маршрут будет: /api/pdf
public class PdfController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IPublishEndpoint _publisher; // Отправка сообщений в очередь
    private readonly IWebHostEnvironment _env; // Доступ к путям файловой системы

    // Конструктор с внедрением зависимостей (DI)
    public PdfController(AppDbContext db, IPublishEndpoint publisher, IWebHostEnvironment env)
    {
        _db = db;
        _publisher = publisher;
        _env = env;
    }

    // POST: /api/pdf/upload
    [HttpPost("upload")]
    public async Task<IActionResult> UploadPdf(IFormFile file)
    {
        //проверяем, что файл есть и это PDF
        if (file == null || file.Length == 0 || !file.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            return BadRequest("Требуется корректный PDF-файл");

        //проверям на уникальное имя файла, чтобы не было беды
        var fileId = Guid.NewGuid();
        var extension = Path.GetExtension(file.FileName);
        var fileName = $"{fileId}{extension}";
        
        //пуь для сохранения: /uploads/
        var uploadsFolder = Path.Combine(_env.ContentRootPath, "uploads");
        Directory.CreateDirectory(uploadsFolder); // Создаём папочку, если нет
        var filePath = Path.Combine(uploadsFolder, fileName);

        // сохраняем файл на диск
        using var stream = new FileStream(filePath, FileMode.Create);
        await file.CopyToAsync(stream);

        // создаю запись в БД со статусом Pending
        var document = new PdfDocument
        {
            Id = fileId,
            FileName = file.FileName,
            FilePath = filePath,
            Status = ProcessingStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _db.PdfDocuments.Add(document);
        await _db.SaveChangesAsync();

        //а щас тправляем сообщение в RabbitMQ для фоновой обработки
        await _publisher.Publish(new PdfProcessingMessage
        {
            DocumentId = document.Id,
            FilePath = document.FilePath
        });

        //возвращаем юзеру  ID созданного документа
        return Ok(new { id = document.Id, message = "Файл загружен, обработка начата" });
    }

    // GET: /api/pdf
    [HttpGet]
    public async Task<IActionResult> GetAllPdfs()
    {
        //берём список документов, сортируем по дате
        var documents = await _db.PdfDocuments
            .OrderByDescending(d => d.CreatedAt)
            .Select(d => new { d.Id, d.FileName, d.Status, d.CreatedAt })
            .ToListAsync();

        return Ok(documents);
    }

    // GET: /api/pdf/{id}/content
    [HttpGet("{id}/content")]
    public async Task<IActionResult> GetPdfContent(Guid id)
    {
        // ищем документ по ID
        var document = await _db.PdfDocuments.FindAsync(id);
        if (document == null)
            return NotFound("Документ не найден");

        //если ещё не обработан — сообщаем юзверю
        if (document.Status != ProcessingStatus.Completed)
            return Ok(new { status = document.Status, message = "Документ ещё обрабатывается" });

        //возвращаем извлечённый текст
        return Ok(new { document.FileName, document.Content });
    }
}