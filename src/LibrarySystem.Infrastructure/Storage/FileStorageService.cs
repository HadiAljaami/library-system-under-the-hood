using LibrarySystem.Domain.Interfaces.Services;

namespace LibrarySystem.Infrastructure.Storage;

/// <summary>
/// File Storage Service — يحفظ ملفات الكتب والأغلفة على القرص.
///
/// في بيئة Production حقيقية ستستخدم Azure Blob Storage أو S3،
/// لكن هنا نستخدم File System لفهم المبدأ.
/// </summary>
public class FileStorageService : IFileStorageService
{
    private readonly string _booksPath;
    private readonly string _coversPath;

    private static readonly string[] AllowedBookExtensions  = { ".pdf" };
    private static readonly string[] AllowedImageExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaxBookSize  = 50 * 1024 * 1024;  // 50 MB
    private const long MaxImageSize = 5  * 1024 * 1024;  // 5 MB

    public FileStorageService(string uploadsBasePath)
    {
        _booksPath  = Path.Combine(uploadsBasePath, "books");
        _coversPath = Path.Combine(uploadsBasePath, "covers");

        // Create directories if they don't exist
        Directory.CreateDirectory(_booksPath);
        Directory.CreateDirectory(_coversPath);
    }

    public async Task<string> SaveBookFileAsync(Stream stream, string originalFileName)
    {
        var ext      = Path.GetExtension(originalFileName).ToLower();
        var fileName = $"{Guid.NewGuid()}{ext}";
        var fullPath = Path.Combine(_booksPath, fileName);

        await using var fs = new FileStream(fullPath, FileMode.Create, FileAccess.Write);
        stream.Position = 0;
        await stream.CopyToAsync(fs);

        return fileName; // نخزن اسم الملف فقط، لا المسار الكامل
    }

    public async Task<string> SaveCoverImageAsync(Stream stream, string originalFileName)
    {
        var ext      = Path.GetExtension(originalFileName).ToLower();
        var fileName = $"{Guid.NewGuid()}{ext}";
        var fullPath = Path.Combine(_coversPath, fileName);

        await using var fs = new FileStream(fullPath, FileMode.Create, FileAccess.Write);
        stream.Position = 0;
        await stream.CopyToAsync(fs);

        return fileName;
    }

    public async Task<Stream> GetBookFileAsync(string filePath)
    {
        var fullPath = Path.Combine(_booksPath, filePath);

        if (!File.Exists(fullPath))
            throw new FileNotFoundException($"Book file not found: {filePath}");

        // نقرأ الملف ثم نُرجع MemoryStream حتى نُغلق FileStream فوراً
        var bytes = await File.ReadAllBytesAsync(fullPath);
        return new MemoryStream(bytes);
    }

    public async Task DeleteFileAsync(string filePath)
    {
        // حاول حذف من books أولاً ثم covers
        var bookPath  = Path.Combine(_booksPath,  filePath);
        var coverPath = Path.Combine(_coversPath, filePath);

        if (File.Exists(bookPath))
            File.Delete(bookPath);
        else if (File.Exists(coverPath))
            File.Delete(coverPath);

        await Task.CompletedTask;
    }

    public bool IsValidBookFile(string fileName, long fileSize)
    {
        var ext = Path.GetExtension(fileName).ToLower();
        return AllowedBookExtensions.Contains(ext) && fileSize <= MaxBookSize;
    }

    public bool IsValidImageFile(string fileName, long fileSize)
    {
        var ext = Path.GetExtension(fileName).ToLower();
        return AllowedImageExtensions.Contains(ext) && fileSize <= MaxImageSize;
    }
}
