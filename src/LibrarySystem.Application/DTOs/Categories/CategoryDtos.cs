namespace LibrarySystem.Application.DTOs.Categories;

public record CategoryDto(
    int     Id,
    string  Name,
    string? Description,
    int     BookCount
);

public record CreateCategoryRequest(
    string  Name,
    string? Description
);
