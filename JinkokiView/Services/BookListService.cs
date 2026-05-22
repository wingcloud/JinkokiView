using Npgsql;

namespace JinkokiView.Services;

public sealed class BookListService
{
    private readonly string _connectionString;

    public BookListService(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("Connection string 'Postgres' is not configured.");
    }

    public async Task<IReadOnlyList<BookRecord>> SearchAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        var books = new List<BookRecord>();

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        const string sql = """
            SELECT
                BookID,
                Kigou,
                Ryakusho,
                Filename,
                Gedai,
                Naidai,
                Kansu,
                Sassu,
                IIIFManifest,
                Tokki,
                EXISTS (
                    SELECT 1
                    FROM Problems p
                    WHERE p.BookID = b.BookID
                ) AS HasProblems,
                EXISTS (
                    SELECT 1
                    FROM ProblemTitles pt
                    WHERE pt.BookID = b.BookID
                ) AS HasProblemTitles
            FROM Books b
            WHERE @query = ''
               OR b.Kigou ILIKE '%' || @query || '%'
               OR b.Ryakusho ILIKE '%' || @query || '%'
               OR b.Filename ILIKE '%' || @query || '%'
               OR b.Gedai ILIKE '%' || @query || '%'
               OR b.Naidai ILIKE '%' || @query || '%'
               OR b.Kansu ILIKE '%' || @query || '%'
               OR b.Sassu ILIKE '%' || @query || '%'
               OR b.Tokki ILIKE '%' || @query || '%'
            ORDER BY b.BookID
            LIMIT 300;
            """;

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("query", query ?? string.Empty);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            books.Add(new BookRecord(
                BookId: reader.GetInt32(0),
                Kigou: reader.GetString(1),
                Ryakusho: reader.GetString(2),
                Filename: reader.GetString(3),
                Gedai: reader.IsDBNull(4) ? null : reader.GetString(4),
                Naidai: reader.IsDBNull(5) ? null : reader.GetString(5),
                Kansu: reader.GetString(6),
                Sassu: reader.GetString(7),
                IIIFManifest: reader.IsDBNull(8) ? null : reader.GetString(8),
                Tokki: reader.IsDBNull(9) ? null : reader.GetString(9),
                HasProblems: reader.GetBoolean(10),
                HasProblemTitles: reader.GetBoolean(11)
            ));
        }

        return books;
    }
}

public sealed record BookRecord(
    int BookId,
    string Kigou,
    string Ryakusho,
    string Filename,
    string? Gedai,
    string? Naidai,
    string Kansu,
    string Sassu,
    string? IIIFManifest,
    string? Tokki,
    bool HasProblems,
    bool HasProblemTitles);