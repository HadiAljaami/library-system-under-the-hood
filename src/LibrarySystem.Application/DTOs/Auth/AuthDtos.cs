namespace LibrarySystem.Application.DTOs.Auth;

public record RegisterRequest(
    string Username,
    string Email,
    string Password
);

public record LoginRequest(
    string Email,
    string Password
);

public record RefreshTokenRequest(
    string RefreshToken
);

public record AuthResponse(
    string  AccessToken,
    string  RefreshToken,
    int     ExpiresIn,    // seconds
    string  Role,
    string  Username
);

public record UserProfileDto(
    int     Id,
    string  Username,
    string  Email,
    string  Role,
    DateTime CreatedAt
);
