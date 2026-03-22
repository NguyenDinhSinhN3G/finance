using FinanceApp.Application.Abstractions;
using FinanceApp.Application.Common;
using FinanceApp.Application.Dtos.Budgets;
using FinanceApp.Domain.Entities;
using FinanceApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Infrastructure.Services;

public class CategoryBudgetService : ICategoryBudgetService
{
    private readonly AppDbContext _db;

    public CategoryBudgetService(AppDbContext db) => _db = db;

    public async Task<ServiceResult<IReadOnlyList<CategoryBudgetDto>>> ListAsync(Guid userId, string? role, CancellationToken ct = default)
    {
        var rows = await _db.UserCategoryBudgets.AsNoTracking()
            .Include(b => b.Category)
            .Where(b => b.UserId == userId && !b.Category.IsDeleted)
            .OrderBy(b => b.Category.Name)
            .ToListAsync(ct);

        var list = rows
            .Where(b => CanReadCategory(b.Category, userId, role))
            .Select(b => new CategoryBudgetDto
            {
                CategoryId = b.CategoryId,
                CategoryName = b.Category.Name,
                MonthlyExpenseLimit = b.MonthlyExpenseLimit
            })
            .ToList();

        return ServiceResult<IReadOnlyList<CategoryBudgetDto>>.Ok(list);
    }

    public async Task<ServiceResult<CategoryBudgetDto>> UpsertAsync(
        Guid userId,
        string? role,
        Guid categoryId,
        UpsertCategoryBudgetRequestDto request,
        CancellationToken ct = default)
    {
        if (request.MonthlyExpenseLimit <= 0)
            return ServiceResult<CategoryBudgetDto>.Fail("VALIDATION_ERROR", "Monthly expense limit must be greater than zero.");

        var category = await _db.Categories.FirstOrDefaultAsync(c => c.Id == categoryId, ct);
        if (category is null || category.IsDeleted)
            return ServiceResult<CategoryBudgetDto>.Fail("NOT_FOUND", "Category not found.");

        if (!CanReadCategory(category, userId, role))
            return ServiceResult<CategoryBudgetDto>.Fail("FORBIDDEN", "You cannot set a budget for this category.");

        var entity = await _db.UserCategoryBudgets.FirstOrDefaultAsync(
            b => b.UserId == userId && b.CategoryId == categoryId, ct);

        var now = DateTime.UtcNow;
        if (entity is null)
        {
            entity = new UserCategoryBudget
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                CategoryId = categoryId,
                MonthlyExpenseLimit = request.MonthlyExpenseLimit,
                CreatedAt = now
            };
            _db.UserCategoryBudgets.Add(entity);
        }
        else
        {
            entity.MonthlyExpenseLimit = request.MonthlyExpenseLimit;
            entity.UpdatedAt = now;
        }

        await _db.SaveChangesAsync(ct);

        return ServiceResult<CategoryBudgetDto>.Ok(new CategoryBudgetDto
        {
            CategoryId = categoryId,
            CategoryName = category.Name,
            MonthlyExpenseLimit = entity.MonthlyExpenseLimit
        });
    }

    public async Task<ServiceResult<object>> DeleteAsync(Guid userId, string? role, Guid categoryId, CancellationToken ct = default)
    {
        var category = await _db.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == categoryId, ct);
        if (category is null || category.IsDeleted)
            return ServiceResult<object>.Fail("NOT_FOUND", "Category not found.");

        if (!CanReadCategory(category, userId, role))
            return ServiceResult<object>.Fail("FORBIDDEN", "You cannot remove a budget for this category.");

        var entity = await _db.UserCategoryBudgets.FirstOrDefaultAsync(
            b => b.UserId == userId && b.CategoryId == categoryId, ct);
        if (entity is null)
            return ServiceResult<object>.Fail("NOT_FOUND", "Budget not found for this category.");

        _db.UserCategoryBudgets.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<object>.Ok(new { message = "Budget removed." });
    }

    private static bool CanReadCategory(Category c, Guid userId, string? role)
    {
        if (c.IsSystem) return true;
        return c.UserId == userId;
    }
}
