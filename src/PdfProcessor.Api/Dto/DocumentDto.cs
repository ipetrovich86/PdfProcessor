namespace PdfProcessor.Api.Dto;

public record UploadResponse(Guid Id, string Filename, string Status);

public record DocumentSummary(Guid Id, string Filename, string Status, DateTime CreatedAt, DateTime? ProcessedAt);

public record DocumentDetail(Guid Id, string Filename, string Status, string? TextContent, string? ErrorMessage, DateTime CreatedAt);
