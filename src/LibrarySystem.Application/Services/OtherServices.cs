using LibrarySystem.Application.DTOs.Authors;
using LibrarySystem.Application.DTOs.Categories;
using LibrarySystem.Application.DTOs.Reviews;
using LibrarySystem.Application.Mapping;
using LibrarySystem.Application.Validation;
using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Entities;
using LibrarySystem.Domain.Interfaces.Repositories;
using LibrarySystem.Shared.Constants;

namespace LibrarySystem.Application.Services;

// ════════════════════════════════════════════════
// AUTHOR SERVICE
// ════════════════════════════════════════════════
public class AuthorService
{
    private readonly IAuthorRepository _authors;

    public AuthorService(IAuthorRepository authors) => _authors = authors;

    public async Task<Result<IEnumerable<AuthorDto>>> GetAllAsync()
    {
        var authors = await _authors.GetAllAsync();
        return Result<IEnumerable<AuthorDto>>.Success(authors.Select(a => a.ToDto()));
    }

    public async Task<Result<AuthorDto>> GetByIdAsync(int id)
    {
        var author = await _authors.GetByIdAsync(id);
        if (author is null)
            return new AppError(ErrorCodes.AuthorNotFound, "المؤلف غير موجود");
        return Result<AuthorDto>.Success(author.ToDto());
    }

    public async Task<Result<AuthorDto>> CreateAsync(CreateAuthorRequest req)
    {
        var v = new Validate();
        v.That("Name", req.Name).NotEmpty().MaxLength(100);
        v.That("Bio",  req.Bio).MaxLength(1000);
        if (!v.Result.IsValid) return v.GetError()!;

        var author = req.ToEntity();
        var id     = await _authors.CreateAsync(author);
        var created = await _authors.GetByIdAsync(id);
        return Result<AuthorDto>.Success(created!.ToDto());
    }

    public async Task<Result<AuthorDto>> UpdateAsync(int id, UpdateAuthorRequest req)
    {
        var author = await _authors.GetByIdAsync(id);
        if (author is null)
            return new AppError(ErrorCodes.AuthorNotFound, "المؤلف غير موجود");

        var v = new Validate();
        v.That("Name", req.Name).NotEmpty().MaxLength(100);
        if (!v.Result.IsValid) return v.GetError()!;

        author.Name        = req.Name;
        author.Bio         = req.Bio;
        author.Nationality = req.Nationality;
        await _authors.UpdateAsync(author);

        var updated = await _authors.GetByIdAsync(id);
        return Result<AuthorDto>.Success(updated!.ToDto());
    }

    public async Task<Result> DeleteAsync(int id)
    {
        if (await _authors.GetByIdAsync(id) is null)
            return new AppError(ErrorCodes.AuthorNotFound, "المؤلف غير موجود");

        if (await _authors.HasBooksAsync(id))
            return new AppError(ErrorCodes.ValidationError, "لا يمكن حذف مؤلف لديه كتب مرتبطة");

        await _authors.DeleteAsync(id);
        return Result.Success();
    }
}

// ════════════════════════════════════════════════
// CATEGORY SERVICE
// ════════════════════════════════════════════════
public class CategoryService
{
    private readonly ICategoryRepository _categories;

    public CategoryService(ICategoryRepository categories) => _categories = categories;

    public async Task<Result<IEnumerable<CategoryDto>>> GetAllAsync()
    {
        var cats = await _categories.GetAllAsync();
        return Result<IEnumerable<CategoryDto>>.Success(cats.Select(c => c.ToDto()));
    }

    public async Task<Result<CategoryDto>> GetByIdAsync(int id)
    {
        var cat = await _categories.GetByIdAsync(id);
        if (cat is null)
            return new AppError(ErrorCodes.CategoryNotFound, "التصنيف غير موجود");
        return Result<CategoryDto>.Success(cat.ToDto());
    }

    public async Task<Result<CategoryDto>> CreateAsync(CreateCategoryRequest req)
    {
        var v = new Validate();
        v.That("Name", req.Name).NotEmpty().MaxLength(100);
        if (!v.Result.IsValid) return v.GetError()!;

        if (await _categories.NameExistsAsync(req.Name))
            return new AppError(ErrorCodes.ValidationError, "هذا التصنيف موجود مسبقاً");

        var cat     = req.ToEntity();
        var id      = await _categories.CreateAsync(cat);
        var created = await _categories.GetByIdAsync(id);
        return Result<CategoryDto>.Success(created!.ToDto());
    }
}

// ════════════════════════════════════════════════
// REVIEW SERVICE
// ════════════════════════════════════════════════
public class ReviewService
{
    private readonly IReviewRepository _reviews;
    private readonly IBookRepository   _books;

    public ReviewService(IReviewRepository reviews, IBookRepository books)
    {
        _reviews = reviews;
        _books   = books;
    }

    public async Task<Result<IEnumerable<ReviewDto>>> GetByBookAsync(int bookId, bool isAdmin)
    {
        if (await _books.GetByIdAsync(bookId) is null)
            return new AppError(ErrorCodes.BookNotFound, "الكتاب غير موجود");

        var reviews = await _reviews.GetByBookIdAsync(bookId, approvedOnly: !isAdmin);
        return Result<IEnumerable<ReviewDto>>.Success(reviews.Select(r => r.ToDto()));
    }

    public async Task<Result<ReviewDto>> CreateAsync(int bookId, int userId, CreateReviewRequest req)
    {
        var v = new Validate();
        v.That("Rating", req.Rating).Between(1, 5);
        if (!v.Result.IsValid) return v.GetError()!;

        if (await _books.GetByIdAsync(bookId) is null)
            return new AppError(ErrorCodes.BookNotFound, "الكتاب غير موجود");

        if (await _reviews.UserAlreadyReviewedAsync(userId, bookId))
            return new AppError(ErrorCodes.ReviewAlreadyExists, "لقد قيّمت هذا الكتاب مسبقاً");

        var review = new Review
        {
            UserId    = userId,
            BookId    = bookId,
            Rating    = req.Rating,
            Comment   = req.Comment,
            CreatedAt = DateTime.UtcNow
        };

        var id      = await _reviews.CreateAsync(review);
        var created = await _reviews.GetByIdAsync(id);
        return Result<ReviewDto>.Success(created!.ToDto());
    }

    public async Task<Result> ApproveAsync(int id)
    {
        if (await _reviews.GetByIdAsync(id) is null)
            return new AppError(ErrorCodes.ReviewNotFound, "التقييم غير موجود");

        await _reviews.ApproveAsync(id);
        return Result.Success();
    }

    public async Task<Result> DeleteAsync(int id)
    {
        if (await _reviews.GetByIdAsync(id) is null)
            return new AppError(ErrorCodes.ReviewNotFound, "التقييم غير موجود");

        await _reviews.DeleteAsync(id);
        return Result.Success();
    }
}
