using Microsoft.AspNetCore.Mvc;
using PdfProcessor.Api.Data;
using PdfProcessor.Api.Dto;
using PdfProcessor.Api.Messaging;
using PdfProcessor.Api.Models;
using PdfProcessor.Common.Messages;

namespace PdfProcessor.Api.Controllers;

[ApiController]
[Route("api/documents")]
[Produces("application/json")]
public class DocumentsController(
    IDocumentRepository repository,
    RabbitMqPublisher publisher,
    IConfiguration config,
    ILogger<DocumentsController> logger) : ControllerBase
{
    private readonly string _storagePath = config["Storage:Path"] ?? "/app/uploads";

    /// <summary>Upload a PDF document for processing.</summary>
    /// <param name="file">PDF file (max 50 MB).</param>
    /// <response code="201">Document accepted and queued for processing.</response>
    /// <response code="400">File is missing, not a PDF, or exceeds the size limit.</response>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(UploadResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Upload(IFormFile file)
    {
        if (file is null || file.Length == 0)
            return BadRequest("No file provided.");

        if (!file.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            return BadRequest("Only PDF files are accepted.");

        if (file.Length > 50 * 1024 * 1024)
            return BadRequest("File size exceeds the 50 MB limit.");

        var documentId = Guid.NewGuid();
        var filePath = Path.Combine(_storagePath, $"{documentId}.pdf");

        Directory.CreateDirectory(_storagePath);
        await using (var stream = System.IO.File.Create(filePath))
            await file.CopyToAsync(stream);

        logger.LogInformation("Saved file {Filename} → {Path}", file.FileName, filePath);

        var document = new Document
        {
            Id = documentId,
            Filename = file.FileName,
            FilePath = filePath,
            Status = DocumentStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        await repository.CreateAsync(document);
        publisher.Publish(new PdfUploadedMessage { DocumentId = documentId, FilePath = filePath });

        return CreatedAtAction(
            nameof(GetContent),
            new { id = documentId },
            new UploadResponse(documentId, file.FileName, DocumentStatus.Pending));
    }

    /// <summary>Return a list of all uploaded documents.</summary>
    /// <response code="200">List of documents ordered by upload date descending.</response>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<DocumentSummary>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        var docs = await repository.GetAllAsync();
        return Ok(docs.Select(d => new DocumentSummary(d.Id, d.Filename, d.Status, d.CreatedAt, d.ProcessedAt)));
    }

    /// <summary>Return the extracted text content for a document.</summary>
    /// <param name="id">Document identifier.</param>
    /// <response code="200">Document detail including extracted text (or error message if processing failed).</response>
    /// <response code="404">Document not found.</response>
    [HttpGet("{id:guid}/content")]
    [ProducesResponseType(typeof(DocumentDetail), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetContent(Guid id)
    {
        var doc = await repository.GetByIdAsync(id);
        if (doc is null)
            return NotFound();

        return Ok(new DocumentDetail(doc.Id, doc.Filename, doc.Status, doc.TextContent, doc.ErrorMessage, doc.CreatedAt));
    }
}

