using MassTransit;
using Microsoft.EntityFrameworkCore;
using Shared.Messages;
using Shared.Models;
using BackgroundWorker.Data;
using System.Text;
using UglyToad.PdfPig; // Библиотека для парсинга PDF

namespace BackgroundWorker.Consumers;

// для очередей
public class PdfProcessingConsumer : IConsumer<PdfProcessingMessage>
{
    private readonly AppDbContext _db;
    private readonly ILogger<PdfProcessingConsumer> _logger;

    public PdfProcessingConsumer(AppDbContext db, ILogger<PdfProcessingConsumer> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<PdfProcessingMessage> context)
    {
        var msg = context.Message;
        _logger.LogInformation("DocumentId={DocumentId}, FilePath={FilePath}", 
            msg.DocumentId, msg.FilePath);

        //Ищем документ в БД
        var document = await _db.PdfDocuments.FindAsync(msg.DocumentId);
        if (document == null)
        {
            _logger.LogError("Документ {DocumentId} не найден в БД", msg.DocumentId);
            return; // Прерываем, чтобы не падать на null
        }

        try
        {
            // меняем статус на "в процессе"
            document.Status = ProcessingStatus.Processing;
            await _db.SaveChangesAsync();

            //извлекаем текст через PdfPig
            string extractedText;
            using var pdf = UglyToad.PdfPig.PdfDocument.Open(msg.FilePath);
            var textBuilder = new StringBuilder();
            
            foreach (var page in pdf.GetPages())
            {
                textBuilder.Append(page.Text);
                textBuilder.AppendLine(); // Разделитель страниц
            }
            extractedText = textBuilder.ToString();

            //сохраняем результат
            document.Content = extractedText;
            document.Status = ProcessingStatus.Completed;
            document.ProcessedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            _logger.LogInformation("пдффайлик {DocumentId} успешно обработан", msg.DocumentId);
        }
        catch (Exception ex)
        {
            //оработка ошибок
            _logger.LogError(ex, "ошибка документа {DocumentId}", msg.DocumentId);
            document.Status = ProcessingStatus.Failed;
            await _db.SaveChangesAsync();            
        }
    }
}