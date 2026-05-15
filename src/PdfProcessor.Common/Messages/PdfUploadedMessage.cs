namespace PdfProcessor.Common.Messages;

public class PdfUploadedMessage
{
    public Guid DocumentId { get; set; }
    public string FilePath { get; set; } = string.Empty;
}
