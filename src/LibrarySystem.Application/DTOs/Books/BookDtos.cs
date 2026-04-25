namespace LibrarySystem.Application.DTOs.Books;

public record BookDto(
    int     Id,
    string  Title,
    int     AuthorId,
    string  AuthorName,
    int     CategoryId,
    string  CategoryName,
    string? ISBN,
    string? Description,
    string? CoverImageUrl,
    long    FileSize,
    string  Language,
    int?    PublishedYear,
    int     DownloadCount,
    double  AverageRating,
    int     ReviewCount,
    DateTime CreatedAt
);

public record BookSummaryDto(
    int     Id,
    string  Title,
    string  AuthorName,
    string  CategoryName,
    string? CoverImageUrl,
    double  AverageRating,
    int     DownloadCount
);

public record CreateBookRequest(
    string  Title,
    int     AuthorId,
    int     CategoryId,
    string? ISBN,
    string? Description,
    string  Language,
    int?    PublishedYear
);

public record UpdateBookRequest(
    string  Title,
    int     AuthorId,
    int     CategoryId,
    string? ISBN,
    string? Description,
    string  Language,
    int?    PublishedYear
);

public record BooksQueryParams(
    int     Page       = 1,
    int     PageSize   = 10,
    string? Search     = null,
    int?    CategoryId = null,
    int?    AuthorId   = null,
    string? Language   = null
);
