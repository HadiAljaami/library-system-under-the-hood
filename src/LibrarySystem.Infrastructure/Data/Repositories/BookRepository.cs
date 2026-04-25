using Microsoft.Data.SqlClient;
using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Entities;
using LibrarySystem.Domain.Interfaces.Repositories;

namespace LibrarySystem.Infrastructure.Data.Repositories;

public class BookRepository : IBookRepository
{
    private readonly DbConnectionFactory _factory;

    public BookRepository(DbConnectionFactory factory) => _factory = factory;

    public async Task<Book?> GetByIdAsync(int id)
    {
        // JOIN مع Authors و Categories في استعلام واحد بدلاً من N+1 queries
        const string sql = @"
            SELECT b.*,
                   a.Name       AS AuthorName,
                   c.Name       AS CategoryName,
                   AVG(CAST(r.Rating AS FLOAT)) AS AverageRating,
                   COUNT(r.Id)  AS ReviewCount
            FROM Books b
            INNER JOIN Authors    a ON b.AuthorId   = a.Id
            INNER JOIN Categories c ON b.CategoryId = c.Id
            LEFT  JOIN Reviews    r ON b.Id         = r.BookId AND r.IsApproved = 1
            WHERE b.Id = @Id AND b.IsActive = 1
            GROUP BY b.Id, b.Title, b.AuthorId, b.CategoryId, b.ISBN, b.Description,
                     b.CoverImagePath, b.FilePath, b.FileSize, b.Language,
                     b.PublishedYear, b.DownloadCount, b.IsActive, b.CreatedAt,
                     a.Name, c.Name";

        await using var conn = await _factory.CreateAndOpenAsync();
        await using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", id);

        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapBook(reader) : null;
    }

    public async Task<PagedResult<Book>> GetAllAsync(
        int page, int pageSize, string? search,
        int? categoryId, int? authorId, string? language)
    {
        // بناء الـ WHERE clause ديناميكياً حسب الفلاتر المُرسَلة
        var conditions = new List<string> { "b.IsActive = 1" };
        var parameters = new List<(string name, object value)>();

        if (!string.IsNullOrWhiteSpace(search))
        {
            conditions.Add("(b.Title LIKE @Search OR a.Name LIKE @Search)");
            parameters.Add(("@Search", $"%{search}%"));
        }
        if (categoryId.HasValue)
        {
            conditions.Add("b.CategoryId = @CategoryId");
            parameters.Add(("@CategoryId", categoryId.Value));
        }
        if (authorId.HasValue)
        {
            conditions.Add("b.AuthorId = @AuthorId");
            parameters.Add(("@AuthorId", authorId.Value));
        }
        if (!string.IsNullOrWhiteSpace(language))
        {
            conditions.Add("b.Language = @Language");
            parameters.Add(("@Language", language));
        }

        var whereClause = string.Join(" AND ", conditions);

        // استعلام العدد الكلي
        var countSql = $@"
            SELECT COUNT(*)
            FROM Books b
            INNER JOIN Authors    a ON b.AuthorId   = a.Id
            INNER JOIN Categories c ON b.CategoryId = c.Id
            WHERE {whereClause}";

        // استعلام الصفحة — OFFSET/FETCH هو الطريقة الصحيحة للـ Pagination في SQL Server
        var dataSql = $@"
            SELECT b.*,
                   a.Name AS AuthorName,
                   c.Name AS CategoryName,
                   AVG(CAST(r.Rating AS FLOAT)) AS AverageRating,
                   COUNT(r.Id) AS ReviewCount
            FROM Books b
            INNER JOIN Authors    a ON b.AuthorId   = a.Id
            INNER JOIN Categories c ON b.CategoryId = c.Id
            LEFT  JOIN Reviews    r ON b.Id = r.BookId AND r.IsApproved = 1
            WHERE {whereClause}
            GROUP BY b.Id, b.Title, b.AuthorId, b.CategoryId, b.ISBN, b.Description,
                     b.CoverImagePath, b.FilePath, b.FileSize, b.Language,
                     b.PublishedYear, b.DownloadCount, b.IsActive, b.CreatedAt,
                     a.Name, c.Name
            ORDER BY b.CreatedAt DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

        await using var conn = await _factory.CreateAndOpenAsync();

        // Count query
        await using var countCmd = new SqlCommand(countSql, conn);
        foreach (var (name, value) in parameters)
            countCmd.Parameters.AddWithValue(name, value);
        var totalCount = (int)(await countCmd.ExecuteScalarAsync())!;

        // Data query
        await using var dataCmd = new SqlCommand(dataSql, conn);
        foreach (var (name, value) in parameters)
            dataCmd.Parameters.AddWithValue(name, value);
        dataCmd.Parameters.AddWithValue("@Offset",   (page - 1) * pageSize);
        dataCmd.Parameters.AddWithValue("@PageSize", pageSize);

        var books = new List<Book>();
        await using var reader = await dataCmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            books.Add(MapBook(reader));

        return new PagedResult<Book>(books, totalCount, page, pageSize);
    }

    public async Task<int> CreateAsync(Book book)
    {
        const string sql = @"
            INSERT INTO Books
                (Title, AuthorId, CategoryId, ISBN, Description,
                 CoverImagePath, FilePath, FileSize, Language,
                 PublishedYear, DownloadCount, IsActive, CreatedAt)
            OUTPUT INSERTED.Id
            VALUES
                (@Title, @AuthorId, @CategoryId, @ISBN, @Description,
                 @CoverImagePath, @FilePath, @FileSize, @Language,
                 @PublishedYear, 0, 1, @CreatedAt)";

        await using var conn = await _factory.CreateAndOpenAsync();
        await using var cmd  = new SqlCommand(sql, conn);
        AddBookParameters(cmd, book);
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task UpdateAsync(Book book)
    {
        const string sql = @"
            UPDATE Books SET
                Title = @Title, AuthorId = @AuthorId, CategoryId = @CategoryId,
                ISBN = @ISBN, Description = @Description, Language = @Language,
                PublishedYear = @PublishedYear,
                CoverImagePath = @CoverImagePath
            WHERE Id = @Id";

        await using var conn = await _factory.CreateAndOpenAsync();
        await using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id",            book.Id);
        cmd.Parameters.AddWithValue("@Title",         book.Title);
        cmd.Parameters.AddWithValue("@AuthorId",      book.AuthorId);
        cmd.Parameters.AddWithValue("@CategoryId",    book.CategoryId);
        cmd.Parameters.AddWithValue("@ISBN",          (object?)book.ISBN          ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Description",   (object?)book.Description   ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Language",      book.Language);
        cmd.Parameters.AddWithValue("@PublishedYear", (object?)book.PublishedYear ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@CoverImagePath",(object?)book.CoverImagePath?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task DeleteAsync(int id)
    {
        const string sql = "UPDATE Books SET IsActive = 0 WHERE Id = @Id";
        await using var conn = await _factory.CreateAndOpenAsync();
        await using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task IncrementDownloadCountAsync(int bookId)
    {
        const string sql = "UPDATE Books SET DownloadCount = DownloadCount + 1 WHERE Id = @Id";
        await using var conn = await _factory.CreateAndOpenAsync();
        await using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", bookId);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<bool> IsbnExistsAsync(string isbn, int? excludeId = null)
    {
        var sql = excludeId.HasValue
            ? "SELECT COUNT(1) FROM Books WHERE ISBN = @ISBN AND Id != @ExcludeId AND IsActive = 1"
            : "SELECT COUNT(1) FROM Books WHERE ISBN = @ISBN AND IsActive = 1";

        await using var conn = await _factory.CreateAndOpenAsync();
        await using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@ISBN", isbn);
        if (excludeId.HasValue)
            cmd.Parameters.AddWithValue("@ExcludeId", excludeId.Value);

        return (int)(await cmd.ExecuteScalarAsync())! > 0;
    }

    // ── Helpers ─────────────────────────────────────────────
    private static void AddBookParameters(SqlCommand cmd, Book book)
    {
        cmd.Parameters.AddWithValue("@Title",         book.Title);
        cmd.Parameters.AddWithValue("@AuthorId",      book.AuthorId);
        cmd.Parameters.AddWithValue("@CategoryId",    book.CategoryId);
        cmd.Parameters.AddWithValue("@ISBN",          (object?)book.ISBN          ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Description",   (object?)book.Description   ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@CoverImagePath",(object?)book.CoverImagePath?? DBNull.Value);
        cmd.Parameters.AddWithValue("@FilePath",      book.FilePath);
        cmd.Parameters.AddWithValue("@FileSize",      book.FileSize);
        cmd.Parameters.AddWithValue("@Language",      book.Language);
        cmd.Parameters.AddWithValue("@PublishedYear", (object?)book.PublishedYear ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@CreatedAt",     book.CreatedAt);
    }

    private static Book MapBook(SqlDataReader r)
    {
        var book = new Book
        {
            Id            = r.GetInt32(r.GetOrdinal("Id")),
            Title         = r.GetString(r.GetOrdinal("Title")),
            AuthorId      = r.GetInt32(r.GetOrdinal("AuthorId")),
            CategoryId    = r.GetInt32(r.GetOrdinal("CategoryId")),
            FilePath      = r.GetString(r.GetOrdinal("FilePath")),
            FileSize      = r.GetInt64(r.GetOrdinal("FileSize")),
            Language      = r.GetString(r.GetOrdinal("Language")),
            DownloadCount = r.GetInt32(r.GetOrdinal("DownloadCount")),
            IsActive      = r.GetBoolean(r.GetOrdinal("IsActive")),
            CreatedAt     = r.GetDateTime(r.GetOrdinal("CreatedAt")),
            AuthorName    = r.GetString(r.GetOrdinal("AuthorName")),
            CategoryName  = r.GetString(r.GetOrdinal("CategoryName")),
        };

        var isbnOrd  = r.GetOrdinal("ISBN");
        var descOrd  = r.GetOrdinal("Description");
        var coverOrd = r.GetOrdinal("CoverImagePath");
        var yearOrd  = r.GetOrdinal("PublishedYear");
        var ratingOrd= r.GetOrdinal("AverageRating");
        var rcntOrd  = r.GetOrdinal("ReviewCount");

        book.ISBN           = r.IsDBNull(isbnOrd)  ? null : r.GetString(isbnOrd);
        book.Description    = r.IsDBNull(descOrd)  ? null : r.GetString(descOrd);
        book.CoverImagePath = r.IsDBNull(coverOrd) ? null : r.GetString(coverOrd);
        book.PublishedYear  = r.IsDBNull(yearOrd)  ? null : r.GetInt32(yearOrd);
        book.AverageRating  = r.IsDBNull(ratingOrd)? null : r.GetDouble(ratingOrd);
        book.ReviewCount    = r.IsDBNull(rcntOrd)  ? 0    : r.GetInt32(rcntOrd);

        return book;
    }
}
