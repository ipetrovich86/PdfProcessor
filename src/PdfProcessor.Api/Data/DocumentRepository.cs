using Dapper;
using Npgsql;
using PdfProcessor.Api.Models;

namespace PdfProcessor.Api.Data;

public class DocumentRepository(string connectionString) : IDocumentRepository
{
    static DocumentRepository()
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    private NpgsqlConnection CreateConnection() => new(connectionString);

    public async Task<Guid> CreateAsync(Document document)
    {
        using var conn = CreateConnection();
        const string sql = """
            INSERT INTO documents (id, filename, file_path, status, created_at)
            VALUES (@Id, @Filename, @FilePath, @Status, @CreatedAt)
            RETURNING id
            """;
        return await conn.ExecuteScalarAsync<Guid>(sql, document);
    }

    public async Task<IEnumerable<Document>> GetAllAsync()
    {
        using var conn = CreateConnection();
        const string sql = """
            SELECT id, filename, file_path, status, created_at, processed_at
            FROM documents
            ORDER BY created_at DESC
            """;
        return await conn.QueryAsync<Document>(sql);
    }

    public async Task<Document?> GetByIdAsync(Guid id)
    {
        using var conn = CreateConnection();
        const string sql = """
            SELECT id, filename, file_path, status, text_content, error_message, created_at, processed_at
            FROM documents
            WHERE id = @id
            """;
        return await conn.QuerySingleOrDefaultAsync<Document>(sql, new { id });
    }
}
