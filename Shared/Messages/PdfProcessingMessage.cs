namespace Shared.Messages;

public class PdfProcessingMessage
{
    public Guid DocumentId { get; set; }
    public string FilePath { get; set; } = string.Empty;
}