using LibrarySystem.Application.DTOs.Authors;
using LibrarySystem.Application.DTOs.Books;
using LibrarySystem.Application.DTOs.Categories;
using LibrarySystem.Application.DTOs.Reviews;
using LibrarySystem.Application.DTOs.Auth;
using LibrarySystem.Domain.Entities;

namespace LibrarySystem.Application.Mapping;

/// <summary>
/// Manual Mapping بدون AutoMapper.
/// كل Entity لها Extension Method تحولها إلى DTO.
/// هذا يوضح ما يفعله AutoMapper بالضبط — لكن بشكل صريح وواضح.
/// </summary>
public static class MappingExtensions
{
    // ─── Book ───────────────────────────────────────────────
    public static BookDto ToDto(this Book b, string? baseUrl = null) => new(
        Id:            b.Id,
        Title:         b.Title,
        AuthorId:      b.AuthorId,
        AuthorName:    b.AuthorName ?? "",
        CategoryId:    b.CategoryId,
        CategoryName:  b.CategoryName ?? "",
        ISBN:          b.ISBN,
        Description:   b.Description,
        CoverImageUrl: b.CoverImagePath is not null
                       ? $"{baseUrl}/uploads/covers/{b.CoverImagePath}"
                       : null,
        FileSize:      b.FileSize,
        Language:      b.Language,
        PublishedYear: b.PublishedYear,
        DownloadCount: b.DownloadCount,
        AverageRating: Math.Round(b.AverageRating ?? 0, 1),
        ReviewCount:   b.ReviewCount,
        CreatedAt:     b.CreatedAt
    );

    public static BookSummaryDto ToSummaryDto(this Book b, string? baseUrl = null) => new(
        Id:            b.Id,
        Title:         b.Title,
        AuthorName:    b.AuthorName ?? "",
        CategoryName:  b.CategoryName ?? "",
        CoverImageUrl: b.CoverImagePath is not null
                       ? $"{baseUrl}/uploads/covers/{b.CoverImagePath}"
                       : null,
        AverageRating: Math.Round(b.AverageRating ?? 0, 1),
        DownloadCount: b.DownloadCount
    );

    public static Book ToEntity(this CreateBookRequest r) => new()
    {
        Title         = r.Title,
        AuthorId      = r.AuthorId,
        CategoryId    = r.CategoryId,
        ISBN          = r.ISBN,
        Description   = r.Description,
        Language      = r.Language,
        PublishedYear = r.PublishedYear,
        CreatedAt     = DateTime.UtcNow
    };

    // ─── Author ─────────────────────────────────────────────
    public static AuthorDto ToDto(this Author a) => new(
        Id:          a.Id,
        Name:        a.Name,
        Bio:         a.Bio,
        Nationality: a.Nationality,
        BookCount:   a.BookCount,
        CreatedAt:   a.CreatedAt
    );

    public static Author ToEntity(this CreateAuthorRequest r) => new()
    {
        Name        = r.Name,
        Bio         = r.Bio,
        Nationality = r.Nationality,
        CreatedAt   = DateTime.UtcNow
    };

    // ─── Category ───────────────────────────────────────────
    public static CategoryDto ToDto(this Category c) => new(
        Id:          c.Id,
        Name:        c.Name,
        Description: c.Description,
        BookCount:   c.BookCount
    );

    public static Category ToEntity(this CreateCategoryRequest r) => new()
    {
        Name        = r.Name,
        Description = r.Description
    };

    // ─── Review ─────────────────────────────────────────────
    public static ReviewDto ToDto(this Review r) => new(
        Id:         r.Id,
        UserId:     r.UserId,
        Username:   r.Username ?? "",
        BookId:     r.BookId,
        Rating:     r.Rating,
        Comment:    r.Comment,
        IsApproved: r.IsApproved,
        CreatedAt:  r.CreatedAt
    );

    // ─── User ────────────────────────────────────────────────
    public static UserProfileDto ToProfileDto(this User u) => new(
        Id:        u.Id,
        Username:  u.Username,
        Email:     u.Email,
        Role:      u.Role,
        CreatedAt: u.CreatedAt
    );
}
