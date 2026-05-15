namespace PdfProcessor.Worker.Data;

public interface IDocumentRepository
{
    Task UpdateStatusAsync(Guid id, string status);
    Task UpdateCompletedAsync(Guid id, string textContent);
    Task UpdateFailedAsync(Guid id, string errorMessage);
}
