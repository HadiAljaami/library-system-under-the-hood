using LibrarySystem.Application.DTOs.Books;
using LibrarySystem.Application.Mapping;
using LibrarySystem.Application.Validation;
using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Entities;
using LibrarySystem.Domain.Interfaces.Repositories;
using LibrarySystem.Domain.Interfaces.Services;
using LibrarySystem.Shared.Constants;

namespace LibrarySystem.Application.Services;

public class BookService
{
    private readonly IBookRepository     _books;
    private readonly IAuthorRepository   _authors;
    private readonly ICategoryRepository _categories;
    private readonly IDownloadRepository _downloads;
    private readonly IFileStorageService _storage;

    public BookService(
        IBookRepository     books,
        IAuthorRepository   authors,
        ICategoryRepository categories,
        IDownloadRepository downloads,
        IFileStorageService storage)
    {
        _books      = books;
        _authors    = authors;
        _categories = categories;
        _downloads  = downloads;
        _storage    = storage;
    }

    public async Task<Result<PagedResult<BookSummaryDto>>> GetAllAsync(BooksQueryParams q, string baseUrl)
    {
        var paged = await _books.GetAllAsync(q.Page, q.PageSize, q.Search, q.CategoryId, q.AuthorId, q.Language);
        var dtos  = paged.Items.Select(b => b.ToSummaryDto(baseUrl));
        return Result<PagedResult<BookSummaryDto>>.Success(
            new PagedResult<BookSummaryDto>(dtos, paged.TotalCount, paged.Page, paged.PageSize));
    }

    public async Task<Result<BookDto>> GetByIdAsync(int id, string baseUrl)
    {
        var book = await _books.GetByIdAsync(id);
        if (book is null)
            return new AppError(ErrorCodes.BookNotFound, "الكتاب غير موجود");
        return Result<BookDto>.Success(book.ToDto(baseUrl));
    }

    public async Task<Result<BookDto>> CreateAsync(CreateBookRequest req, Stream? bookFile,
        string? bookFileName, Stream? coverFile, string? coverFileName, string baseUrl)
    {
        // Validate request fields
        var v = new Validate();
        v.That("Title",      req.Title).NotEmpty().MaxLength(200);
        v.That("Language",   req.Language).NotEmpty().MaxLength(30);
        v.That("AuthorId",   req.AuthorId).Required();
        v.That("CategoryId", req.CategoryId).Required();
        if (!v.Result.IsValid) return v.GetError()!;

        // Validate ISBN uniqueness
        if (!string.IsNullOrWhiteSpace(req.ISBN) && await _books.IsbnExistsAsync(req.ISBN))
            return new AppError(ErrorCodes.ValidationError, "هذا الـ ISBN مستخدم مسبقاً");

        // Validate foreign keys
        if (await _authors.GetByIdAsync(req.AuthorId) is null)
            return new AppError(ErrorCodes.AuthorNotFound, "المؤلف غير موجود");
        if (await _categories.GetByIdAsync(req.CategoryId) is null)
            return new AppError(ErrorCodes.CategoryNotFound, "التصنيف غير موجود");

        // Validate & save book file (required)
        if (bookFile is null || string.IsNullOrWhiteSpace(bookFileName))
            return new AppError(ErrorCodes.ValidationError, "ملف الكتاب مطلوب");

        if (!_storage.IsValidBookFile(bookFileName, bookFile.Length))
            return new AppError(ErrorCodes.InvalidFileType, "يُسمح فقط بملفات PDF بحجم أقصى 50MB");

        var book = req.ToEntity();
        book.FilePath = await _storage.SaveBookFileAsync(bookFile, bookFileName);
        book.FileSize = bookFile.Length;

        // Cover image (optional)
        if (coverFile is not null && !string.IsNullOrWhiteSpace(coverFileName))
        {
            if (_storage.IsValidImageFile(coverFileName, coverFile.Length))
                book.CoverImagePath = await _storage.SaveCoverImageAsync(coverFile, coverFileName);
        }

        var id      = await _books.CreateAsync(book);
        var created = await _books.GetByIdAsync(id);
        return Result<BookDto>.Success(created!.ToDto(baseUrl));
    }

    public async Task<Result<BookDto>> UpdateAsync(int id, UpdateBookRequest req, string baseUrl)
    {
        var book = await _books.GetByIdAsync(id);
        if (book is null)
            return new AppError(ErrorCodes.BookNotFound, "الكتاب غير موجود");

        var v = new Validate();
        v.That("Title",    req.Title).NotEmpty().MaxLength(200);
        v.That("Language", req.Language).NotEmpty().MaxLength(30);
        v.That("AuthorId",   req.AuthorId).Required();
        v.That("CategoryId", req.CategoryId).Required();
        if (!v.Result.IsValid) return v.GetError()!;

        if (!string.IsNullOrWhiteSpace(req.ISBN) && await _books.IsbnExistsAsync(req.ISBN, id))
            return new AppError(ErrorCodes.ValidationError, "هذا الـ ISBN مستخدم مسبقاً");

        if (await _authors.GetByIdAsync(req.AuthorId) is null)
            return new AppError(ErrorCodes.AuthorNotFound, "المؤلف غير موجود");
        if (await _categories.GetByIdAsync(req.CategoryId) is null)
            return new AppError(ErrorCodes.CategoryNotFound, "التصنيف غير موجود");

        book.Title         = req.Title;
        book.AuthorId      = req.AuthorId;
        book.CategoryId    = req.CategoryId;
        book.ISBN          = req.ISBN;
        book.Description   = req.Description;
        book.Language      = req.Language;
        book.PublishedYear = req.PublishedYear;

        await _books.UpdateAsync(book);
        var updated = await _books.GetByIdAsync(id);
        return Result<BookDto>.Success(updated!.ToDto(baseUrl));
    }

    public async Task<Result> DeleteAsync(int id)
    {
        var book = await _books.GetByIdAsync(id);
        if (book is null)
            return new AppError(ErrorCodes.BookNotFound, "الكتاب غير موجود");

        // Delete physical files
        await _storage.DeleteFileAsync(book.FilePath);
        if (book.CoverImagePath is not null)
            await _storage.DeleteFileAsync(book.CoverImagePath);

        await _books.DeleteAsync(id);
        return Result.Success();
    }

    public async Task<Result<Stream>> DownloadAsync(int bookId, int userId, string ipAddress)
    {
        var book = await _books.GetByIdAsync(bookId);
        if (book is null || !book.IsActive)
            return new AppError(ErrorCodes.BookNotFound, "الكتاب غير موجود");

        var stream = await _storage.GetBookFileAsync(book.FilePath);

        // Log download
        await _downloads.LogAsync(new Download
        {
            UserId       = userId,
            BookId       = bookId,
            DownloadedAt = DateTime.UtcNow,
            IPAddress    = ipAddress
        });
        await _books.IncrementDownloadCountAsync(bookId);

        return Result<Stream>.Success(stream);
    }
}
