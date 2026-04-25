using Microsoft.Data.SqlClient;

namespace LibrarySystem.Infrastructure.Data;

/// <summary>
/// Factory للـ SqlConnection — بدلاً من DbContext في EF Core.
///
/// لماذا نحتاجها؟
///   - SqlConnection تحتاج Connection String
///   - نريد مكاناً واحداً يحمل هذا الـ String
///   - كل Repository يطلب connection جديدة عند الحاجة (تُغلق تلقائياً بعد الاستخدام)
///
/// استخدامها:
///   await using var conn = _factory.Create();
///   await conn.OpenAsync();
///   // نفذ SQL queries
///   // الـ conn تُغلق تلقائياً عند نهاية using block
/// </summary>
public class DbConnectionFactory
{
    private readonly string _connectionString;

    public DbConnectionFactory(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("Connection string cannot be empty");

        _connectionString = connectionString;
    }

    /// <summary>
    /// يُنشئ SqlConnection جديدة (لا يفتحها — الـ Repository يفتحها)
    /// </summary>
    public SqlConnection Create() => new(_connectionString);

    /// <summary>
    /// يُنشئ ويفتح الاتصال في خطوة واحدة
    /// </summary>
    public async Task<SqlConnection> CreateAndOpenAsync()
    {
        var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync();
        return conn;
    }
}
