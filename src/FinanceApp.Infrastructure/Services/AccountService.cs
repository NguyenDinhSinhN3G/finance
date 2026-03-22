using FinanceApp.Application.Abstractions;
using FinanceApp.Application.Common;
using FinanceApp.Application.Dtos.Accounts;
using FinanceApp.Domain.Entities;
using FinanceApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Infrastructure.Services;

public class AccountService : IAccountService
{
    private readonly AppDbContext _db;

    public AccountService(AppDbContext db) => _db = db;

    public async Task<ServiceResult<IReadOnlyList<AccountDto>>> ListAsync(Guid userId, CancellationToken ct = default)
    {
        var system = await _db.Accounts.AsNoTracking()
            .Where(a => a.IsSystem && !a.IsDeleted)
            .ToListAsync(ct);

        var mine = await _db.Accounts.AsNoTracking()
            .Where(a => !a.IsSystem && a.UserId == userId && !a.IsDeleted)
            .ToListAsync(ct);

        var all = system.Concat(mine).OrderBy(a => a.Name).Select(Map).ToList();
        return ServiceResult<IReadOnlyList<AccountDto>>.Ok(all);
    }

    public async Task<ServiceResult<AccountDto>> GetByIdAsync(Guid id, Guid userId, CancellationToken ct = default)
    {
        var a = await _db.Accounts.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (a is null || a.IsDeleted)
            return ServiceResult<AccountDto>.Fail("NOT_FOUND", "Account not found.");

        if (!CanUse(a, userId))
            return ServiceResult<AccountDto>.Fail("FORBIDDEN", "You cannot access this account.");

        return ServiceResult<AccountDto>.Ok(Map(a));
    }

    public async Task<ServiceResult<AccountDto>> CreateAsync(CreateAccountRequestDto request, Guid userId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return ServiceResult<AccountDto>.Fail("VALIDATION_ERROR", "Name is required.");

        var name = request.Name.Trim();
        if (await _db.Accounts.AnyAsync(a => !a.IsDeleted && a.UserId == userId && !a.IsSystem && a.Name == name, ct))
            return ServiceResult<AccountDto>.Fail("CONFLICT", "You already have an account with this name.");

        var entity = new Account
        {
            Id = Guid.NewGuid(),
            Name = name,
            Balance = 0,
            UserId = userId,
            IsSystem = false,
            CreatedAt = DateTime.UtcNow
        };

        _db.Accounts.Add(entity);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<AccountDto>.Ok(Map(entity));
    }

    public async Task<ServiceResult<AccountDto>> UpdateAsync(Guid id, UpdateAccountRequestDto request, Guid userId, CancellationToken ct = default)
    {
        var entity = await _db.Accounts.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null || entity.IsDeleted)
            return ServiceResult<AccountDto>.Fail("NOT_FOUND", "Account not found.");

        if (entity.IsSystem)
            return ServiceResult<AccountDto>.Fail("FORBIDDEN", "System accounts cannot be renamed via this API.");

        if (entity.UserId != userId)
            return ServiceResult<AccountDto>.Fail("FORBIDDEN", "You cannot update this account.");

        if (string.IsNullOrWhiteSpace(request.Name))
            return ServiceResult<AccountDto>.Fail("VALIDATION_ERROR", "Name is required.");

        var name = request.Name.Trim();
        if (await _db.Accounts.AnyAsync(a => !a.IsDeleted && a.UserId == userId && !a.IsSystem && a.Name == name && a.Id != id, ct))
            return ServiceResult<AccountDto>.Fail("CONFLICT", "You already have an account with this name.");

        entity.Name = name;
        await _db.SaveChangesAsync(ct);
        return ServiceResult<AccountDto>.Ok(Map(entity));
    }

    public async Task<ServiceResult<object>> SoftDeleteAsync(Guid id, Guid userId, CancellationToken ct = default)
    {
        var entity = await _db.Accounts.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null || entity.IsDeleted)
            return ServiceResult<object>.Fail("NOT_FOUND", "Account not found.");

        if (entity.IsSystem)
            return ServiceResult<object>.Fail("FORBIDDEN", "System accounts cannot be deleted.");

        if (entity.UserId != userId)
            return ServiceResult<object>.Fail("FORBIDDEN", "You cannot delete this account.");

        var hasTx = await _db.Transactions.AnyAsync(t => !t.IsDeleted && t.AccountId == id, ct);
        if (hasTx)
            return ServiceResult<object>.Fail("CONFLICT", "Cannot delete an account that has transactions.");

        entity.IsDeleted = true;
        entity.DeletedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return ServiceResult<object>.Ok(new { message = "Account deleted." });
    }

    private static bool CanUse(Account a, Guid userId) =>
        a.IsSystem || a.UserId == userId;

    private static AccountDto Map(Account a) => new()
    {
        Id = a.Id,
        Name = a.Name,
        Balance = a.Balance,
        UserId = a.UserId,
        IsSystem = a.IsSystem
    };
}
