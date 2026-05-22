using Npgsql;
using NpgsqlTypes;

namespace JinkokiView.Services;

public sealed class ProblemSearchService
{
    private readonly string _connectionString;

    public ProblemSearchService(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("Postgres")
                            ?? throw new InvalidOperationException("Connection string 'Postgres' is not configured.");
    }

    public async Task<IReadOnlyList<ProblemRecord>> SearchAsync(
        string query,
        int? bookId = null,
        CancellationToken cancellationToken = default)
    {
        var problems = new List<ProblemRecord>();

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        const string sql = """
                           SELECT
                               ProblemID,
                               BookID,
                               BookTitle,
                               ImageNum,
                               Kind,
                               Content,
                               NormalizedContent,
                               IIIFmanifest,
                               NULL::real AS Similarity
                           FROM Problems
                           WHERE (@bookId IS NULL OR BookID = @bookId)
                           AND (@query = ''
                              OR NormalizedContent ILIKE '%' || @query || '%'
                              )
                           ORDER BY ProblemID
                           LIMIT 200;
                           """;

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("query", query ?? string.Empty);
        
        var bookIdParameter = command.Parameters.Add("bookId", NpgsqlDbType.Integer);
        bookIdParameter.Value = bookId.HasValue ? bookId.Value : DBNull.Value;


        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            problems.Add(ReadProblemRecord(reader));
        }

        return problems;
    }

    public async Task<IReadOnlyList<ProblemRecord>> SearchSimilarAsync(
        int sourceProblemId,
        string normalizedContent,
        double minimumSimilarity = 0.2,
        int limit = 100,
        CancellationToken cancellationToken = default)
    {
        var problems = new List<ProblemRecord>();

        if (string.IsNullOrWhiteSpace(normalizedContent))
        {
            return problems;
        }

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        const string sql = """
                           SELECT
                               ProblemID,
                               BookID,
                               BookTitle,
                               ImageNum,
                               Kind,
                               Content,
                               NormalizedContent,
                               IIIFmanifest,
                               similarity(NormalizedContent, @normalizedContent) AS Similarity
                           FROM Problems
                           WHERE ProblemID <> @sourceProblemId
                             AND NormalizedContent IS NOT NULL
                             AND similarity(NormalizedContent, @normalizedContent) >= @minimumSimilarity
                           ORDER BY Similarity DESC, ProblemID
                           LIMIT @limit;
                           """;

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("sourceProblemId", sourceProblemId);
        command.Parameters.AddWithValue("normalizedContent", normalizedContent);
        command.Parameters.AddWithValue("minimumSimilarity", minimumSimilarity);
        command.Parameters.AddWithValue("limit", limit);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            problems.Add(ReadProblemRecord(reader));
        }

        return problems;
    }

    public async Task<IReadOnlyList<ProblemRecord>> SearchNeighborhoodAsync(String bookTitle, int imageNum,
        int limit = 100,
        CancellationToken cancellationToken = default)
    {
        var problems = new List<ProblemRecord>();

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        const string sql = """
                           SELECT
                               ProblemID,
                               BookID,
                               BookTitle,
                               ImageNum,
                               Kind,
                               Content,
                               NormalizedContent,
                               IIIFmanifest,
                               NULL::real AS Similarity
                           FROM Problems
                           WHERE BookTitle = @bookTitle
                             AND ImageNum >= @imageNum-5
                             AND ImageNum <= @imageNum+5
                           ORDER BY ImageNum, ProblemID
                           LIMIT @limit;
                           """;

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("bookTitle", bookTitle);
        command.Parameters.AddWithValue("imageNum", imageNum);
        command.Parameters.AddWithValue("limit", limit);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            problems.Add(ReadProblemRecord(reader));
        }

        return problems;
    }

    private static ProblemRecord ReadProblemRecord(NpgsqlDataReader reader)
    {
        return new ProblemRecord(
            ProblemId: reader.GetInt32(0),
            BookId: reader.IsDBNull(1) ? null : reader.GetInt32(1),
            BookTitle: reader.IsDBNull(2) ? null : reader.GetString(2),
            ImageNum: reader.IsDBNull(3) ? null : reader.GetInt32(3),
            Kind: reader.IsDBNull(4) ? null : reader.GetString(4),
            Content: reader.IsDBNull(5) ? null : reader.GetString(5),
            NormalizedContent: reader.IsDBNull(6) ? null : reader.GetString(6),
            IIIFmanifest: reader.IsDBNull(7) ? null : reader.GetString(7),
            Similarity: reader.IsDBNull(8) ? null : reader.GetDouble(8)
        );
    }
}

public sealed record ProblemRecord(
            int ProblemId,
            int? BookId,
            string? BookTitle,
            int? ImageNum,
            string? Kind,
            string? Content,
            string? NormalizedContent,
            string? IIIFmanifest,
            double? Similarity);