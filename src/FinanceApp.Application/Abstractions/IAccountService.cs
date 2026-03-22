using FinanceApp.Application.Common;
using FinanceApp.Application.Dtos.Accounts;

namespace FinanceApp.Application.Abstractions;

public interface IAccountService
{
    Task<ServiceResult<IReadOnlyList<AccountDto>>> ListAsync(Guid userId, CancellationToken ct = default);
    Task<ServiceResult<AccountDto>> GetByIdAsync(Guid id, Guid userId, CancellationToken ct = default);
    Task<ServiceResult<AccountDto>> CreateAsync(CreateAccountRequestDto request, Guid userId, CancellationToken ct = default);
    Task<ServiceResult<AccountDto>> UpdateAsync(Guid id, UpdateAccountRequestDto request, Guid userId, CancellationToken ct = default);
    Task<ServiceResult<object>> SoftDeleteAsync(Guid id, Guid userId, CancellationToken ct = default);
}
