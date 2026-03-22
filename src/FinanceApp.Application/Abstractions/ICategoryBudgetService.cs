using FinanceApp.Application.Common;
using FinanceApp.Application.Dtos.Budgets;

namespace FinanceApp.Application.Abstractions;

public interface ICategoryBudgetService
{
    Task<ServiceResult<IReadOnlyList<CategoryBudgetDto>>> ListAsync(Guid userId, string? role, CancellationToken ct = default);
    Task<ServiceResult<CategoryBudgetDto>> UpsertAsync(Guid userId, string? role, Guid categoryId, UpsertCategoryBudgetRequestDto request, CancellationToken ct = default);
    Task<ServiceResult<object>> DeleteAsync(Guid userId, string? role, Guid categoryId, CancellationToken ct = default);
}
