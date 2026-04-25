namespace LibrarySystem.Application.DTOs.Reviews;

public record ReviewDto(
    int      Id,
    int      UserId,
    string   Username,
    int      BookId,
    byte     Rating,
    string?  Comment,
    bool     IsApproved,
    DateTime CreatedAt
);

public record CreateReviewRequest(
    byte    Rating,
    string? Comment
);
