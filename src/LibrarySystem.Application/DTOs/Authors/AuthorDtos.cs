namespace LibrarySystem.Application.DTOs.Authors;

public record AuthorDto(
    int     Id,
    string  Name,
    string? Bio,
    string? Nationality,
    int     BookCount,
    DateTime CreatedAt
);

public record CreateAuthorRequest(
    string  Name,
    string? Bio,
    string? Nationality
);

public record UpdateAuthorRequest(
    string  Name,
    string? Bio,
    string? Nationality
);
