using FinanceApp.Application.Common;
using FinanceApp.Application.Dtos.Categories;

namespace FinanceApp.Application.Abstractions;

public interface ICategoryService
{
    Task<ServiceResult<IReadOnlyList<CategoryDto>>> ListAsync(Guid userId, string? role, CancellationToken ct = default);
    Task<ServiceResult<CategoryDto>> GetByIdAsync(Guid id, Guid userId, string? role, CancellationToken ct = default);
    Task<ServiceResult<CategoryDto>> CreateAsync(CreateCategoryRequestDto request, Guid userId, string? role, CancellationToken ct = default);
    Task<ServiceResult<CategoryDto>> UpdateAsync(Guid id, UpdateCategoryRequestDto request, Guid userId, string? role, CancellationToken ct = default);
    Task<ServiceResult<object>> SoftDeleteAsync(Guid id, Guid userId, string? role, CancellationToken ct = default);
}
