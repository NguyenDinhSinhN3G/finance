using FinanceApp.Application.Common;
using FinanceApp.Application.Dtos.Auth;

namespace FinanceApp.Application.Abstractions;

public interface IAuthService
{
    Task<ServiceResult<AuthResponseDto>> RegisterAsync(RegisterRequestDto request, CancellationToken ct = default);
    Task<ServiceResult<AuthResponseDto>> LoginAsync(LoginRequestDto request, CancellationToken ct = default);
    Task<ServiceResult<AuthResponseDto>> RefreshAsync(RefreshRequestDto request, CancellationToken ct = default);
    Task<ServiceResult<object>> ChangePasswordAsync(Guid userId, ChangePasswordRequestDto request, CancellationToken ct = default);
    Task<ServiceResult<UserProfileDto>> UpdateProfileAsync(Guid userId, UpdateProfileRequestDto request, CancellationToken ct = default);
    Task<ServiceResult<UserProfileDto>> GetProfileAsync(Guid userId, CancellationToken ct = default);
}
