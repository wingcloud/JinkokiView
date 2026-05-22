using Npgsql;
using NpgsqlTypes;

namespace JinkokiView.Services;

public sealed class ProblemTitleSearchService
{
    private readonly string _connectionString;

    public ProblemTitleSearchService(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("Connection string 'Postgres' is not configured.");
    }

    public async Task<IReadOnlyList<ProblemTitleRecord>> SearchAsync(
        string query,
        int? bookId = null,
        CancellationToken cancellationToken = default)
    {
        var titles = new List<ProblemTitleRecord>();

        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        const string sql = """
            SELECT
                pt.ProblemTitleID,
                pt.UnifiedProblemName,
                pt.BookID,
                b.Ryakusho,
                b.Kigou,
                b.IIIFManifest,
                pt.JoNumber,
                pt.KanName,
                pt.ProblemIdxTitle,
                pt.ProblemIdxTitleNoFurigana,
                pt.ProblemIdxTitleImageNum,
                pt.ProblemTitle,
                pt.ProblemTitleNoFurigana,
                pt.ProblemTitleImageNum,
                pt.Chuki
            FROM ProblemTitles pt
            LEFT JOIN Books b ON b.BookID = pt.BookID
            WHERE (@bookId IS NULL OR pt.BookID = @bookId)
              AND (
                  @query = ''
                  OR pt.UnifiedProblemName ILIKE '%' || @query || '%'
                  OR pt.JoNumber ILIKE '%' || @query || '%'
                  OR pt.KanName ILIKE '%' || @query || '%'
                  OR pt.ProblemIdxTitle ILIKE '%' || @query || '%'
                  OR pt.ProblemIdxTitleNoFurigana ILIKE '%' || @query || '%'
                  OR pt.ProblemTitle ILIKE '%' || @query || '%'
                  OR pt.ProblemTitleNoFurigana ILIKE '%' || @query || '%'
                  OR pt.Chuki ILIKE '%' || @query || '%'
                  OR b.Ryakusho ILIKE '%' || @query || '%'
                  OR b.Kigou ILIKE '%' || @query || '%'
              )
            ORDER BY pt.ProblemTitleID
            LIMIT 300;
            """;

        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("query", query ?? string.Empty);
        var bookIdParameter = command.Parameters.Add("bookId", NpgsqlDbType.Integer);
        bookIdParameter.Value = bookId.HasValue ? bookId.Value : DBNull.Value;

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            titles.Add(new ProblemTitleRecord(
                ProblemTitleId: reader.GetInt32(0),
                UnifiedProblemName: reader.IsDBNull(1) ? null : reader.GetString(1),
                BookId: reader.IsDBNull(2) ? null : reader.GetInt32(2),
                BookRyakusho: reader.IsDBNull(3) ? null : reader.GetString(3),
                BookKigou: reader.IsDBNull(4) ? null : reader.GetString(4),
                IIIFManifest: reader.IsDBNull(5) ? null : reader.GetString(5),
                JoNumber: reader.IsDBNull(6) ? null : reader.GetString(6),
                KanName: reader.IsDBNull(7) ? null : reader.GetString(7),
                ProblemIdxTitle: reader.IsDBNull(8) ? null : reader.GetString(8),
                ProblemIdxTitleNoFurigana: reader.IsDBNull(9) ? null : reader.GetString(9),
                ProblemIdxTitleImageNum: reader.IsDBNull(10) ? null : reader.GetInt32(10),
                ProblemTitle: reader.IsDBNull(11) ? null : reader.GetString(11),
                ProblemTitleNoFurigana: reader.IsDBNull(12) ? null : reader.GetString(12),
                ProblemTitleImageNum: reader.IsDBNull(13) ? null : reader.GetInt32(13),
                Chuki: reader.IsDBNull(14) ? null : reader.GetString(14)
            ));
        }

        return titles;
    }
}

public sealed record ProblemTitleRecord(
    int ProblemTitleId,
    string? UnifiedProblemName,
    int? BookId,
    string? BookRyakusho,
    string? BookKigou,
    string? IIIFManifest,
    string? JoNumber,
    string? KanName,
    string? ProblemIdxTitle,
    string? ProblemIdxTitleNoFurigana,
    int? ProblemIdxTitleImageNum,
    string? ProblemTitle,
    string? ProblemTitleNoFurigana,
    int? ProblemTitleImageNum,
    string? Chuki);