using LibrarySystem.Domain.Common;

namespace LibrarySystem.Domain.Interfaces.Services;

// DTOs referenced by interfaces — defined in Application layer
// These interfaces use object to avoid circular dependency;
// concrete types are in Application.DTOs

public interface IPasswordHasher
{
    (string hash, string salt) Hash(string password);
    bool Verify(string password, string hash, string salt);
}

public interface IJwtProvider
{
    string GenerateAccessToken(int userId, string email, string role);
    string GenerateRefreshToken();
    (bool isValid, int userId, string role) ValidateAccessToken(string token);
}

public interface IFileStorageService
{
    Task<string> SaveBookFileAsync(Stream stream, string fileName);
    Task<string> SaveCoverImageAsync(Stream stream, string fileName);
    Task<Stream> GetBookFileAsync(string filePath);
    Task         DeleteFileAsync(string filePath);
    bool         IsValidBookFile(string fileName, long fileSize);
    bool         IsValidImageFile(string fileName, long fileSize);
}
