using FinanceApp.Application.Abstractions;
using FinanceApp.Application.Common;
using FinanceApp.Application.Dtos.Categories;
using FinanceApp.Domain.Common;
using FinanceApp.Domain.Entities;
using FinanceApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Infrastructure.Services;

public class CategoryService : ICategoryService
{
    private readonly AppDbContext _db;

    public CategoryService(AppDbContext db) => _db = db;

    public async Task<ServiceResult<IReadOnlyList<CategoryDto>>> ListAsync(Guid userId, string? role, CancellationToken ct = default)
    {
        var system = await _db.Categories.AsNoTracking()
            .Where(c => c.IsSystem && !c.IsDeleted)
            .ToListAsync(ct);

        var mine = await _db.Categories.AsNoTracking()
            .Where(c => !c.IsSystem && c.UserId == userId && !c.IsDeleted)
            .ToListAsync(ct);

        var all = system.Concat(mine).OrderBy(c => c.Name).Select(Map).ToList();
        return ServiceResult<IReadOnlyList<CategoryDto>>.Ok(all);
    }

    public async Task<ServiceResult<CategoryDto>> GetByIdAsync(Guid id, Guid userId, string? role, CancellationToken ct = default)
    {
        var c = await _db.Categories.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c is null || c.IsDeleted)
            return ServiceResult<CategoryDto>.Fail("NOT_FOUND", "Category not found.");

        if (!CanRead(c, userId, role))
            return ServiceResult<CategoryDto>.Fail("FORBIDDEN", "You cannot access this category.");

        return ServiceResult<CategoryDto>.Ok(Map(c));
    }

    public async Task<ServiceResult<CategoryDto>> CreateAsync(CreateCategoryRequestDto request, Guid userId, string? role, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return ServiceResult<CategoryDto>.Fail("VALIDATION_ERROR", "Name is required.");

        var isSystem = request.IsSystem;
        if (isSystem && role != Roles.Admin)
            return ServiceResult<CategoryDto>.Fail("FORBIDDEN", "Only administrators can create system categories.");

        var name = request.Name.Trim();
        if (await NameConflictAsync(name, userId, isSystem, null, ct))
            return ServiceResult<CategoryDto>.Fail("CONFLICT", "A category with this name already exists.");

        var entity = new Category
        {
            Id = Guid.NewGuid(),
            Name = name,
            IsSystem = isSystem,
            UserId = isSystem ? null : userId,
            CreatedAt = DateTime.UtcNow
        };

        _db.Categories.Add(entity);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<CategoryDto>.Ok(Map(entity));
    }

    public async Task<ServiceResult<CategoryDto>> UpdateAsync(Guid id, UpdateCategoryRequestDto request, Guid userId, string? role, CancellationToken ct = default)
    {
        var entity = await _db.Categories.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null || entity.IsDeleted)
            return ServiceResult<CategoryDto>.Fail("NOT_FOUND", "Category not found.");

        if (!CanManage(entity, userId, role))
            return ServiceResult<CategoryDto>.Fail("FORBIDDEN", "You cannot update this category.");

        if (string.IsNullOrWhiteSpace(request.Name))
            return ServiceResult<CategoryDto>.Fail("VALIDATION_ERROR", "Name is required.");

        var name = request.Name.Trim();
        if (await NameConflictAsync(name, userId, entity.IsSystem, entity.Id, ct))
            return ServiceResult<CategoryDto>.Fail("CONFLICT", "A category with this name already exists.");

        entity.Name = name;
        await _db.SaveChangesAsync(ct);
        return ServiceResult<CategoryDto>.Ok(Map(entity));
    }

    public async Task<ServiceResult<object>> SoftDeleteAsync(Guid id, Guid userId, string? role, CancellationToken ct = default)
    {
        var entity = await _db.Categories.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null || entity.IsDeleted)
            return ServiceResult<object>.Fail("NOT_FOUND", "Category not found.");

        if (!CanManage(entity, userId, role))
            return ServiceResult<object>.Fail("FORBIDDEN", "You cannot delete this category.");

        entity.IsDeleted = true;
        entity.DeletedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return ServiceResult<object>.Ok(new { message = "Category deleted." });
    }

    private async Task<bool> NameConflictAsync(string name, Guid userId, bool isSystem, Guid? excludeId, CancellationToken ct)
    {
        var q = _db.Categories.Where(c => !c.IsDeleted && c.Name == name);
        if (excludeId.HasValue)
            q = q.Where(c => c.Id != excludeId.Value);

        if (isSystem)
            return await q.AnyAsync(c => c.IsSystem, ct);

        return await q.AnyAsync(c => !c.IsSystem && c.UserId == userId, ct);
    }

    private static bool CanRead(Category c, Guid userId, string? role)
    {
        if (c.IsSystem) return true;
        return c.UserId == userId;
    }

    private static bool CanManage(Category c, Guid userId, string? role)
    {
        if (c.IsSystem) return role == Roles.Admin;
        return c.UserId == userId;
    }

    private static CategoryDto Map(Category c) => new()
    {
        Id = c.Id,
        Name = c.Name,
        UserId = c.UserId,
        IsSystem = c.IsSystem,
        ParentId = c.ParentId
    };
}
