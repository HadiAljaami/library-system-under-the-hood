using Microsoft.Data.SqlClient;
using LibrarySystem.Domain.Entities;
using LibrarySystem.Domain.Interfaces.Repositories;

namespace LibrarySystem.Infrastructure.Data.Repositories;

/// <summary>
/// UserRepository — كل العمليات على جدول Users باستخدام Raw SQL فقط.
///
/// بدلاً من: _context.Users.FirstOrDefaultAsync(u => u.Email == email)
/// نكتب:   SELECT TOP 1 * FROM Users WHERE Email = @Email
///
/// مهم: دائماً نستخدم Parameterized Queries (SqlCommand مع Parameters)
/// لمنع SQL Injection — لا نضع القيم مباشرة في الـ Query string.
/// </summary>
public class UserRepository : IUserRepository
{
    private readonly DbConnectionFactory _factory;

    public UserRepository(DbConnectionFactory factory) => _factory = factory;

    public async Task<User?> GetByIdAsync(int id)
    {
        const string sql = "SELECT * FROM Users WHERE Id = @Id AND IsActive = 1";

        await using var conn = await _factory.CreateAndOpenAsync();
        await using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id", id);

        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapUser(reader) : null;
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        const string sql = "SELECT * FROM Users WHERE Email = @Email";

        await using var conn = await _factory.CreateAndOpenAsync();
        await using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Email", email.ToLower());

        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapUser(reader) : null;
    }

    public async Task<User?> GetByUsernameAsync(string username)
    {
        const string sql = "SELECT * FROM Users WHERE Username = @Username";

        await using var conn = await _factory.CreateAndOpenAsync();
        await using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Username", username);

        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapUser(reader) : null;
    }

    public async Task<User?> GetByRefreshTokenAsync(string refreshToken)
    {
        const string sql = "SELECT * FROM Users WHERE RefreshToken = @Token AND IsActive = 1";

        await using var conn = await _factory.CreateAndOpenAsync();
        await using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Token", refreshToken);

        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() ? MapUser(reader) : null;
    }

    public async Task<int> CreateAsync(User user)
    {
        const string sql = @"
            INSERT INTO Users (Username, Email, PasswordHash, PasswordSalt, Role, IsActive, CreatedAt)
            OUTPUT INSERTED.Id
            VALUES (@Username, @Email, @PasswordHash, @PasswordSalt, @Role, 1, @CreatedAt)";

        await using var conn = await _factory.CreateAndOpenAsync();
        await using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Username",     user.Username);
        cmd.Parameters.AddWithValue("@Email",        user.Email);
        cmd.Parameters.AddWithValue("@PasswordHash", user.PasswordHash);
        cmd.Parameters.AddWithValue("@PasswordSalt", user.PasswordSalt);
        cmd.Parameters.AddWithValue("@Role",         user.Role);
        cmd.Parameters.AddWithValue("@CreatedAt",    user.CreatedAt);

        // OUTPUT INSERTED.Id يرجع الـ Id المولّد تلقائياً بعد الإدخال
        return (int)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task UpdateRefreshTokenAsync(int userId, string? token, DateTime? expiry)
    {
        const string sql = @"
            UPDATE Users
            SET RefreshToken = @Token, RefreshTokenExpiry = @Expiry
            WHERE Id = @Id";

        await using var conn = await _factory.CreateAndOpenAsync();
        await using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Id",     userId);
        cmd.Parameters.AddWithValue("@Token",  (object?)token  ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Expiry", (object?)expiry ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<bool> EmailExistsAsync(string email)
    {
        const string sql = "SELECT COUNT(1) FROM Users WHERE Email = @Email";

        await using var conn = await _factory.CreateAndOpenAsync();
        await using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Email", email.ToLower());

        return (int)(await cmd.ExecuteScalarAsync())! > 0;
    }

    public async Task<bool> UsernameExistsAsync(string username)
    {
        const string sql = "SELECT COUNT(1) FROM Users WHERE Username = @Username";

        await using var conn = await _factory.CreateAndOpenAsync();
        await using var cmd  = new SqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@Username", username);

        return (int)(await cmd.ExecuteScalarAsync())! > 0;
    }

    // ────────────────────────────────────────────────────────
    // Manual mapping: SqlDataReader → User entity
    // هذا ما يفعله EF Core تلقائياً — نحن نكتبه يدوياً لنفهمه
    // ────────────────────────────────────────────────────────
    private static User MapUser(SqlDataReader r) => new()
    {
        Id                  = r.GetInt32(r.GetOrdinal("Id")),
        Username            = r.GetString(r.GetOrdinal("Username")),
        Email               = r.GetString(r.GetOrdinal("Email")),
        PasswordHash        = r.GetString(r.GetOrdinal("PasswordHash")),
        PasswordSalt        = r.GetString(r.GetOrdinal("PasswordSalt")),
        Role                = r.GetString(r.GetOrdinal("Role")),
        IsActive            = r.GetBoolean(r.GetOrdinal("IsActive")),
        RefreshToken        = r.IsDBNull(r.GetOrdinal("RefreshToken"))
                              ? null : r.GetString(r.GetOrdinal("RefreshToken")),
        RefreshTokenExpiry  = r.IsDBNull(r.GetOrdinal("RefreshTokenExpiry"))
                              ? null : r.GetDateTime(r.GetOrdinal("RefreshTokenExpiry")),
        CreatedAt           = r.GetDateTime(r.GetOrdinal("CreatedAt"))
    };
}
