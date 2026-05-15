using Dapper;
using Npgsql;

namespace PdfProcessor.Worker.Data;

public class DocumentRepository(string connectionString) : IDocumentRepository
{
    static DocumentRepository()
    {
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    private NpgsqlConnection CreateConnection() => new(connectionString);

    public async Task UpdateStatusAsync(Guid id, string status)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            "UPDATE documents SET status = @status WHERE id = @id",
            new { id, status });
    }

    public async Task UpdateCompletedAsync(Guid id, string textContent)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            """
            UPDATE documents
            SET status       = 'completed',
                text_content = @textContent,
                processed_at = NOW()
            WHERE id = @id
            """,
            new { id, textContent });
    }

    public async Task UpdateFailedAsync(Guid id, string errorMessage)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            """
            UPDATE documents
            SET status        = 'failed',
                error_message = @errorMessage,
                processed_at  = NOW()
            WHERE id = @id
            """,
            new { id, errorMessage });
    }
}
