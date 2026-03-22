using FinanceApp.Application.Abstractions;
using FinanceApp.Application.Common;
using FinanceApp.Application.Dtos.Auth;
using FinanceApp.Domain.Common;
using FinanceApp.Domain.Entities;
using FinanceApp.Infrastructure.Identity;
using FinanceApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Infrastructure.Services;

public class AuthService : IAuthService
{
    private const int MinPasswordLength = 6;

    private readonly AppDbContext _db;
    private readonly JwtTokenService _tokens;

    public AuthService(AppDbContext db, JwtTokenService tokens)
    {
        _db = db;
        _tokens = tokens;
    }

    public async Task<ServiceResult<AuthResponseDto>> RegisterAsync(RegisterRequestDto request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.FullName) || string.IsNullOrWhiteSpace(request.Password))
            return ServiceResult<AuthResponseDto>.Fail("VALIDATION_ERROR", "Username, email, full name, and password are required.");

        if (request.Password.Length < MinPasswordLength)
            return ServiceResult<AuthResponseDto>.Fail("VALIDATION_ERROR", $"Password must be at least {MinPasswordLength} characters.");

        var username = request.Username.Trim();
        var email = request.Email.Trim().ToLowerInvariant();

        if (await _db.Users.AnyAsync(u => u.Username == username, ct))
            return ServiceResult<AuthResponseDto>.Fail("CONFLICT", "Username is already taken.");

        if (await _db.Users.AnyAsync(u => u.Email == email, ct))
            return ServiceResult<AuthResponseDto>.Fail("CONFLICT", "Email is already registered.");

        var user = new User
        {
            Id = Guid.NewGuid(),
            Username = username,
            Email = email,
            Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
            FullName = request.FullName.Trim(),
            PasswordHash = PasswordHasher.Hash(request.Password),
            Role = Roles.User,
            CreatedAt = DateTime.UtcNow
        };

        var refresh = _tokens.CreateRefreshToken();
        user.RefreshToken = refresh.Token;
        user.RefreshTokenExpiresUtc = refresh.ExpiresUtc;

        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);

        return ServiceResult<AuthResponseDto>.Ok(BuildAuthResponse(user));
    }

    public async Task<ServiceResult<AuthResponseDto>> LoginAsync(LoginRequestDto request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.UsernameOrEmail) || string.IsNullOrWhiteSpace(request.Password))
            return ServiceResult<AuthResponseDto>.Fail("VALIDATION_ERROR", "Credentials are required.");

        var key = request.UsernameOrEmail.Trim();
        var user = await _db.Users.FirstOrDefaultAsync(
            u => u.Username == key || u.Email == key.ToLowerInvariant(), ct);

        if (user is null || !PasswordHasher.Verify(request.Password, user.PasswordHash))
            return ServiceResult<AuthResponseDto>.Fail("UNAUTHORIZED", "Invalid username or password.");

        var refresh = _tokens.CreateRefreshToken();
        user.RefreshToken = refresh.Token;
        user.RefreshTokenExpiresUtc = refresh.ExpiresUtc;
        await _db.SaveChangesAsync(ct);

        return ServiceResult<AuthResponseDto>.Ok(BuildAuthResponse(user));
    }

    public async Task<ServiceResult<AuthResponseDto>> RefreshAsync(RefreshRequestDto request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            return ServiceResult<AuthResponseDto>.Fail("VALIDATION_ERROR", "Refresh token is required.");

        var user = await _db.Users.FirstOrDefaultAsync(u => u.RefreshToken == request.RefreshToken, ct);
        if (user is null || user.RefreshTokenExpiresUtc is null || user.RefreshTokenExpiresUtc < DateTime.UtcNow)
            return ServiceResult<AuthResponseDto>.Fail("UNAUTHORIZED", "Invalid or expired refresh token.");

        var refresh = _tokens.CreateRefreshToken();
        user.RefreshToken = refresh.Token;
        user.RefreshTokenExpiresUtc = refresh.ExpiresUtc;
        await _db.SaveChangesAsync(ct);

        return ServiceResult<AuthResponseDto>.Ok(BuildAuthResponse(user));
    }

    public async Task<ServiceResult<object>> ChangePasswordAsync(Guid userId, ChangePasswordRequestDto request, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(request.NewPassword) || request.NewPassword.Length < MinPasswordLength)
            return ServiceResult<object>.Fail("VALIDATION_ERROR", $"New password must be at least {MinPasswordLength} characters.");

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null)
            return ServiceResult<object>.Fail("NOT_FOUND", "User not found.");

        if (!PasswordHasher.Verify(request.CurrentPassword, user.PasswordHash))
            return ServiceResult<object>.Fail("VALIDATION_ERROR", "Current password is incorrect.");

        user.PasswordHash = PasswordHasher.Hash(request.NewPassword);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<object>.Ok(new { message = "Password updated." });
    }

    public async Task<ServiceResult<UserProfileDto>> UpdateProfileAsync(Guid userId, UpdateProfileRequestDto request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.FullName))
            return ServiceResult<UserProfileDto>.Fail("VALIDATION_ERROR", "Full name is required.");

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null)
            return ServiceResult<UserProfileDto>.Fail("NOT_FOUND", "User not found.");

        user.FullName = request.FullName.Trim();
        user.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
        await _db.SaveChangesAsync(ct);

        return ServiceResult<UserProfileDto>.Ok(MapProfile(user));
    }

    public async Task<ServiceResult<UserProfileDto>> GetProfileAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null)
            return ServiceResult<UserProfileDto>.Fail("NOT_FOUND", "User not found.");
        return ServiceResult<UserProfileDto>.Ok(MapProfile(user));
    }

    private AuthResponseDto BuildAuthResponse(User user)
    {
        var access = _tokens.CreateAccessToken(user.Id, user.Role);
        return new AuthResponseDto
        {
            AccessToken = access.Token,
            RefreshToken = user.RefreshToken ?? string.Empty,
            AccessTokenExpiresUtc = access.ExpiresUtc,
            User = MapProfile(user)
        };
    }

    private static UserProfileDto MapProfile(User u) => new()
    {
        Id = u.Id,
        Username = u.Username,
        Email = u.Email,
        Phone = u.Phone,
        FullName = u.FullName,
        Role = u.Role
    };
}
