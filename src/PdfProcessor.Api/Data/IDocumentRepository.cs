using PdfProcessor.Api.Models;

namespace PdfProcessor.Api.Data;

public interface IDocumentRepository
{
    Task<Guid> CreateAsync(Document document);
    Task<IEnumerable<Document>> GetAllAsync();
    Task<Document?> GetByIdAsync(Guid id);
}
