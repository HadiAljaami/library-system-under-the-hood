using Microsoft.Data.SqlClient;
using LibrarySystem.Domain.Entities;
using LibrarySystem.Domain.Interfaces.Repositories;

namespace LibrarySystem.Infrastructure.Data.Repositories;

// ════════════════════════════════════════════════
// AUTHOR REPOSITORY
// ════════════════════════════════════════════════
public class AuthorRepository : IAuthorRepository
{
    private readonly DbConnectionFactory _factory;
    public AuthorRepository(DbConnectionFactory factory) => _factory = factory;

    public async Task<Author?> GetByIdAsync(int id)
    {
        const string sql = @"
            SELECT a.*, COUNT(b.Id) AS BookCount
            FROM Authors a
            LEFT JOIN Books b ON a.Id = b.AuthorId AND b.IsActive = 1
            WHERE a.Id = @Id
            GROUP BY a.Id, a.Name, a.Bio, a.Nationality, a.CreatedAt";

        await using var conn = await _factory.CreateAndOpenAsync();
        await using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", id);
        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapAuthor(reader) : null;
    }

    public async Task<IEnumerable<Author>> GetAllAsync()
    {
        const string sql = @"
            SELECT a.*, COUNT(b.Id) AS BookCount
            FROM Authors a
            LEFT JOIN Books b ON a.Id = b.AuthorId AND b.IsActive = 1
            GROUP BY a.Id, a.Name, a.Bio, a.Nationality, a.CreatedAt
            ORDER BY a.Name";

        await using var conn = await _factory.CreateAndOpenAsync();
        await using var cmd  = new SqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync();

        var authors = new List<Author>();
        while (await reader.ReadAsync())
            authors.Add(MapAuthor(reader));
        return authors;
    }

    public async Task<int> CreateAsync(Author author)
    {
        const string sql = @"
            INSERT INTO Authors (Name, Bio, Nationality, CreatedAt)
            OUTPUT INSERTED.Id
            VALUES (@Name, @Bio, @Nationality, @CreatedAt)";

        await using var conn = await _factory.CreateAndOpenAsync();
        await using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Name",        author.Name);
        cmd.Parameters.AddWithValue("@Bio",         (object?)author.Bio         ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Nationality", (object?)author.Nationality ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@CreatedAt",   author.CreatedAt);
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task UpdateAsync(Author author)
    {
        const string sql = @"
            UPDATE Authors SET Name=@Name, Bio=@Bio, Nationality=@Nationality
            WHERE Id=@Id";

        await using var conn = await _factory.CreateAndOpenAsync();
        await using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id",          author.Id);
        cmd.Parameters.AddWithValue("@Name",        author.Name);
        cmd.Parameters.AddWithValue("@Bio",         (object?)author.Bio         ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Nationality", (object?)author.Nationality ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task DeleteAsync(int id)
    {
        const string sql = "DELETE FROM Authors WHERE Id = @Id";
        await using var conn = await _factory.CreateAndOpenAsync();
        await using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<bool> HasBooksAsync(int authorId)
    {
        const string sql = "SELECT COUNT(1) FROM Books WHERE AuthorId=@Id AND IsActive=1";
        await using var conn = await _factory.CreateAndOpenAsync();
        await using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", authorId);
        return (int)(await cmd.ExecuteScalarAsync())! > 0;
    }

    private static Author MapAuthor(SqlDataReader r) => new()
    {
        Id          = r.GetInt32(r.GetOrdinal("Id")),
        Name        = r.GetString(r.GetOrdinal("Name")),
        Bio         = r.IsDBNull(r.GetOrdinal("Bio"))         ? null : r.GetString(r.GetOrdinal("Bio")),
        Nationality = r.IsDBNull(r.GetOrdinal("Nationality")) ? null : r.GetString(r.GetOrdinal("Nationality")),
        CreatedAt   = r.GetDateTime(r.GetOrdinal("CreatedAt")),
        BookCount   = r.GetInt32(r.GetOrdinal("BookCount"))
    };
}

// ════════════════════════════════════════════════
// CATEGORY REPOSITORY
// ════════════════════════════════════════════════
public class CategoryRepository : ICategoryRepository
{
    private readonly DbConnectionFactory _factory;
    public CategoryRepository(DbConnectionFactory factory) => _factory = factory;

    public async Task<Category?> GetByIdAsync(int id)
    {
        const string sql = @"
            SELECT c.*, COUNT(b.Id) AS BookCount
            FROM Categories c
            LEFT JOIN Books b ON c.Id = b.CategoryId AND b.IsActive = 1
            WHERE c.Id = @Id
            GROUP BY c.Id, c.Name, c.Description";

        await using var conn = await _factory.CreateAndOpenAsync();
        await using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", id);
        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapCategory(reader) : null;
    }

    public async Task<IEnumerable<Category>> GetAllAsync()
    {
        const string sql = @"
            SELECT c.*, COUNT(b.Id) AS BookCount
            FROM Categories c
            LEFT JOIN Books b ON c.Id = b.CategoryId AND b.IsActive = 1
            GROUP BY c.Id, c.Name, c.Description
            ORDER BY c.Name";

        await using var conn   = await _factory.CreateAndOpenAsync();
        await using var cmd    = new SqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync();

        var cats = new List<Category>();
        while (await reader.ReadAsync())
            cats.Add(MapCategory(reader));
        return cats;
    }

    public async Task<int> CreateAsync(Category category)
    {
        const string sql = @"
            INSERT INTO Categories (Name, Description)
            OUTPUT INSERTED.Id
            VALUES (@Name, @Description)";

        await using var conn = await _factory.CreateAndOpenAsync();
        await using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Name",        category.Name);
        cmd.Parameters.AddWithValue("@Description", (object?)category.Description ?? DBNull.Value);
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task UpdateAsync(Category category)
    {
        const string sql = "UPDATE Categories SET Name=@Name, Description=@Desc WHERE Id=@Id";
        await using var conn = await _factory.CreateAndOpenAsync();
        await using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id",   category.Id);
        cmd.Parameters.AddWithValue("@Name", category.Name);
        cmd.Parameters.AddWithValue("@Desc", (object?)category.Description ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<bool> NameExistsAsync(string name, int? excludeId = null)
    {
        var sql = excludeId.HasValue
            ? "SELECT COUNT(1) FROM Categories WHERE Name=@Name AND Id != @ExId"
            : "SELECT COUNT(1) FROM Categories WHERE Name=@Name";

        await using var conn = await _factory.CreateAndOpenAsync();
        await using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Name", name);
        if (excludeId.HasValue) cmd.Parameters.AddWithValue("@ExId", excludeId.Value);
        return (int)(await cmd.ExecuteScalarAsync())! > 0;
    }

    private static Category MapCategory(SqlDataReader r) => new()
    {
        Id          = r.GetInt32(r.GetOrdinal("Id")),
        Name        = r.GetString(r.GetOrdinal("Name")),
        Description = r.IsDBNull(r.GetOrdinal("Description")) ? null : r.GetString(r.GetOrdinal("Description")),
        BookCount   = r.GetInt32(r.GetOrdinal("BookCount"))
    };
}

// ════════════════════════════════════════════════
// REVIEW REPOSITORY
// ════════════════════════════════════════════════
public class ReviewRepository : IReviewRepository
{
    private readonly DbConnectionFactory _factory;
    public ReviewRepository(DbConnectionFactory factory) => _factory = factory;

    public async Task<Review?> GetByIdAsync(int id)
    {
        const string sql = @"
            SELECT r.*, u.Username
            FROM Reviews r
            INNER JOIN Users u ON r.UserId = u.Id
            WHERE r.Id = @Id";

        await using var conn   = await _factory.CreateAndOpenAsync();
        await using var cmd    = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", id);
        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapReview(reader) : null;
    }

    public async Task<IEnumerable<Review>> GetByBookIdAsync(int bookId, bool approvedOnly = true)
    {
        var sql = @"
            SELECT r.*, u.Username
            FROM Reviews r
            INNER JOIN Users u ON r.UserId = u.Id
            WHERE r.BookId = @BookId" +
            (approvedOnly ? " AND r.IsApproved = 1" : "") +
            " ORDER BY r.CreatedAt DESC";

        await using var conn   = await _factory.CreateAndOpenAsync();
        await using var cmd    = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@BookId", bookId);
        await using var reader = await cmd.ExecuteReaderAsync();

        var reviews = new List<Review>();
        while (await reader.ReadAsync())
            reviews.Add(MapReview(reader));
        return reviews;
    }

    public async Task<int> CreateAsync(Review review)
    {
        const string sql = @"
            INSERT INTO Reviews (UserId, BookId, Rating, Comment, IsApproved, CreatedAt)
            OUTPUT INSERTED.Id
            VALUES (@UserId, @BookId, @Rating, @Comment, 0, @CreatedAt)";

        await using var conn = await _factory.CreateAndOpenAsync();
        await using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@UserId",    review.UserId);
        cmd.Parameters.AddWithValue("@BookId",    review.BookId);
        cmd.Parameters.AddWithValue("@Rating",    review.Rating);
        cmd.Parameters.AddWithValue("@Comment",   (object?)review.Comment ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@CreatedAt", review.CreatedAt);
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task ApproveAsync(int id)
    {
        const string sql = "UPDATE Reviews SET IsApproved = 1 WHERE Id = @Id";
        await using var conn = await _factory.CreateAndOpenAsync();
        await using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task DeleteAsync(int id)
    {
        const string sql = "DELETE FROM Reviews WHERE Id = @Id";
        await using var conn = await _factory.CreateAndOpenAsync();
        await using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<bool> UserAlreadyReviewedAsync(int userId, int bookId)
    {
        const string sql = "SELECT COUNT(1) FROM Reviews WHERE UserId=@UserId AND BookId=@BookId";
        await using var conn = await _factory.CreateAndOpenAsync();
        await using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@UserId", userId);
        cmd.Parameters.AddWithValue("@BookId", bookId);
        return (int)(await cmd.ExecuteScalarAsync())! > 0;
    }

    private static Review MapReview(SqlDataReader r) => new()
    {
        Id         = r.GetInt32(r.GetOrdinal("Id")),
        UserId     = r.GetInt32(r.GetOrdinal("UserId")),
        BookId     = r.GetInt32(r.GetOrdinal("BookId")),
        Rating     = r.GetByte(r.GetOrdinal("Rating")),
        Comment    = r.IsDBNull(r.GetOrdinal("Comment")) ? null : r.GetString(r.GetOrdinal("Comment")),
        IsApproved = r.GetBoolean(r.GetOrdinal("IsApproved")),
        CreatedAt  = r.GetDateTime(r.GetOrdinal("CreatedAt")),
        Username   = r.GetString(r.GetOrdinal("Username"))
    };
}

// ════════════════════════════════════════════════
// DOWNLOAD REPOSITORY
// ════════════════════════════════════════════════
public class DownloadRepository : IDownloadRepository
{
    private readonly DbConnectionFactory _factory;
    public DownloadRepository(DbConnectionFactory factory) => _factory = factory;

    public async Task LogAsync(Download download)
    {
        const string sql = @"
            INSERT INTO Downloads (UserId, BookId, DownloadedAt, IPAddress)
            VALUES (@UserId, @BookId, @DownloadedAt, @IP)";

        await using var conn = await _factory.CreateAndOpenAsync();
        await using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@UserId",      download.UserId);
        cmd.Parameters.AddWithValue("@BookId",      download.BookId);
        cmd.Parameters.AddWithValue("@DownloadedAt",download.DownloadedAt);
        cmd.Parameters.AddWithValue("@IP",          (object?)download.IPAddress ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<IEnumerable<Download>> GetByUserIdAsync(int userId)
    {
        const string sql = @"
            SELECT d.*, b.Title AS BookTitle
            FROM Downloads d
            INNER JOIN Books b ON d.BookId = b.Id
            WHERE d.UserId = @UserId
            ORDER BY d.DownloadedAt DESC";

        await using var conn   = await _factory.CreateAndOpenAsync();
        await using var cmd    = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@UserId", userId);
        await using var reader = await cmd.ExecuteReaderAsync();

        var downloads = new List<Download>();
        while (await reader.ReadAsync())
            downloads.Add(new Download
            {
                Id           = reader.GetInt32(reader.GetOrdinal("Id")),
                UserId       = reader.GetInt32(reader.GetOrdinal("UserId")),
                BookId       = reader.GetInt32(reader.GetOrdinal("BookId")),
                DownloadedAt = reader.GetDateTime(reader.GetOrdinal("DownloadedAt")),
                IPAddress    = reader.IsDBNull(reader.GetOrdinal("IPAddress")) ? null : reader.GetString(reader.GetOrdinal("IPAddress")),
                BookTitle    = reader.GetString(reader.GetOrdinal("BookTitle"))
            });
        return downloads;
    }

    public async Task<bool> UserDownloadedBookAsync(int userId, int bookId)
    {
        const string sql = "SELECT COUNT(1) FROM Downloads WHERE UserId=@UserId AND BookId=@BookId";
        await using var conn = await _factory.CreateAndOpenAsync();
        await using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@UserId", userId);
        cmd.Parameters.AddWithValue("@BookId", bookId);
        return (int)(await cmd.ExecuteScalarAsync())! > 0;
    }
}
