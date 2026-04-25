using LibrarySystem.Application.DTOs.Auth;
using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Entities;
using LibrarySystem.Domain.Interfaces.Repositories;
using LibrarySystem.Domain.Interfaces.Services;
using LibrarySystem.Application.Mapping;
using LibrarySystem.Application.Validation;
using LibrarySystem.Shared.Constants;

namespace LibrarySystem.Application.Services;

public class AuthService
{
    private readonly IUserRepository  _users;
    private readonly IPasswordHasher  _hasher;
    private readonly IJwtProvider     _jwt;

    public AuthService(IUserRepository users, IPasswordHasher hasher, IJwtProvider jwt)
    {
        _users  = users;
        _hasher = hasher;
        _jwt    = jwt;
    }

    public async Task<Result<AuthResponse>> RegisterAsync(RegisterRequest req)
    {
        var v = new Validate();
        v.That("Username", req.Username).NotEmpty().MinLength(3).MaxLength(50);
        v.That("Email",    req.Email).NotEmpty().IsEmail().MaxLength(100);
        v.That("Password", req.Password).NotEmpty().MinLength(8).HasUppercase().HasDigit();
        if (!v.Result.IsValid) return v.GetError()!;

        if (await _users.EmailExistsAsync(req.Email))
            return new AppError(ErrorCodes.EmailAlreadyExists, "البريد الإلكتروني مستخدم مسبقاً");

        if (await _users.UsernameExistsAsync(req.Username))
            return new AppError(ErrorCodes.UsernameAlreadyExists, "اسم المستخدم مستخدم مسبقاً");

        var (hash, salt) = _hasher.Hash(req.Password);
        var user = new User
        {
            Username     = req.Username.Trim(),
            Email        = req.Email.Trim().ToLower(),
            PasswordHash = hash,
            PasswordSalt = salt,
            Role         = Roles.User,
            CreatedAt    = DateTime.UtcNow
        };

        var userId       = await _users.CreateAsync(user);
        var accessToken  = _jwt.GenerateAccessToken(userId, user.Email, user.Role);
        var refreshToken = _jwt.GenerateRefreshToken();
        await _users.UpdateRefreshTokenAsync(userId, refreshToken, DateTime.UtcNow.AddDays(7));

        return Result<AuthResponse>.Success(new AuthResponse(accessToken, refreshToken, 3600, user.Role, user.Username));
    }

    public async Task<Result<AuthResponse>> LoginAsync(LoginRequest req)
    {
        var v = new Validate();
        v.That("Email",    req.Email).NotEmpty().IsEmail();
        v.That("Password", req.Password).NotEmpty();
        if (!v.Result.IsValid) return v.GetError()!;

        var user = await _users.GetByEmailAsync(req.Email.Trim().ToLower());
        if (user is null || !user.IsActive)
            return new AppError(ErrorCodes.InvalidCredentials, "البريد الإلكتروني أو كلمة المرور غير صحيحة");

        if (!_hasher.Verify(req.Password, user.PasswordHash, user.PasswordSalt))
            return new AppError(ErrorCodes.InvalidCredentials, "البريد الإلكتروني أو كلمة المرور غير صحيحة");

        var accessToken  = _jwt.GenerateAccessToken(user.Id, user.Email, user.Role);
        var refreshToken = _jwt.GenerateRefreshToken();
        await _users.UpdateRefreshTokenAsync(user.Id, refreshToken, DateTime.UtcNow.AddDays(7));

        return Result<AuthResponse>.Success(new AuthResponse(accessToken, refreshToken, 3600, user.Role, user.Username));
    }

    public async Task<Result<AuthResponse>> RefreshAsync(RefreshTokenRequest req)
    {
        var v = new Validate();
        v.That("RefreshToken", req.RefreshToken).NotEmpty();
        if (!v.Result.IsValid) return v.GetError()!;

        var user = await _users.GetByRefreshTokenAsync(req.RefreshToken);
        if (user is null || user.RefreshTokenExpiry < DateTime.UtcNow)
            return new AppError(ErrorCodes.InvalidToken, "الـ Refresh Token غير صالح أو منتهي الصلاحية");

        var accessToken  = _jwt.GenerateAccessToken(user.Id, user.Email, user.Role);
        var refreshToken = _jwt.GenerateRefreshToken();
        await _users.UpdateRefreshTokenAsync(user.Id, refreshToken, DateTime.UtcNow.AddDays(7));

        return Result<AuthResponse>.Success(new AuthResponse(accessToken, refreshToken, 3600, user.Role, user.Username));
    }

    public async Task<Result> LogoutAsync(int userId)
    {
        await _users.UpdateRefreshTokenAsync(userId, null, null);
        return Result.Success();
    }

    public async Task<Result<UserProfileDto>> GetProfileAsync(int userId)
    {
        var user = await _users.GetByIdAsync(userId);
        if (user is null)
            return new AppError(ErrorCodes.UserNotFound, "المستخدم غير موجود");
        return Result<UserProfileDto>.Success(user.ToProfileDto());
    }
}
