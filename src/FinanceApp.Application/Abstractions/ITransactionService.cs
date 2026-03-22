using FinanceApp.Application.Common;
using FinanceApp.Application.Dtos.Transactions;

namespace FinanceApp.Application.Abstractions;

public interface ITransactionService
{
    Task<ServiceResult<PagedResult<TransactionDto>>> ListAsync(Guid userId, TransactionQueryDto query, CancellationToken ct = default);
    Task<ServiceResult<TransactionDto>> GetByIdAsync(Guid id, Guid userId, CancellationToken ct = default);
    Task<ServiceResult<TransactionDto>> CreateAsync(CreateTransactionRequestDto request, Guid userId, CancellationToken ct = default);
    Task<ServiceResult<TransactionDto>> UpdateAsync(Guid id, UpdateTransactionRequestDto request, Guid userId, CancellationToken ct = default);
    Task<ServiceResult<object>> SoftDeleteAsync(Guid id, Guid userId, CancellationToken ct = default);
}
