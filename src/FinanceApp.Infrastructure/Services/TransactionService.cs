using FinanceApp.Application.Abstractions;
using FinanceApp.Application.Common;
using FinanceApp.Application.Dtos.Transactions;
using FinanceApp.Domain.Common;
using FinanceApp.Domain.Entities;
using FinanceApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Infrastructure.Services;

public class TransactionService : ITransactionService
{
    private readonly AppDbContext _db;

    public TransactionService(AppDbContext db) => _db = db;

    public async Task<ServiceResult<PagedResult<TransactionDto>>> ListAsync(Guid userId, TransactionQueryDto query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var q = _db.Transactions.AsNoTracking()
            .Include(t => t.Account)
            .Include(t => t.Category)
            .Where(t => t.UserId == userId && !t.IsDeleted);

        if (query.FromUtc.HasValue)
            q = q.Where(t => t.TransactionDate >= query.FromUtc.Value);
        if (query.ToUtc.HasValue)
            q = q.Where(t => t.TransactionDate <= query.ToUtc.Value);
        if (query.AccountId.HasValue)
            q = q.Where(t => t.AccountId == query.AccountId.Value);
        if (query.CategoryId.HasValue)
            q = q.Where(t => t.CategoryId == query.CategoryId.Value);
        if (!string.IsNullOrWhiteSpace(query.Type))
            q = q.Where(t => t.Type == query.Type);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = $"%{query.Search.Trim()}%";
            q = q.Where(t =>
                (t.Note != null && EF.Functions.ILike(t.Note, term)) ||
                (t.Location != null && EF.Functions.ILike(t.Location, term)) ||
                EF.Functions.ILike(t.Account!.Name, term) ||
                EF.Functions.ILike(t.Category!.Name, term));
        }

        var total = await q.CountAsync(ct);
        var items = await q
            .OrderByDescending(t => t.TransactionDate)
            .ThenByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return ServiceResult<PagedResult<TransactionDto>>.Ok(new PagedResult<TransactionDto>
        {
            Data = items.Select(Map).ToList(),
            Total = total,
            Page = page,
            PageSize = pageSize
        });
    }

    public async Task<ServiceResult<TransactionDto>> GetByIdAsync(Guid id, Guid userId, CancellationToken ct = default)
    {
        var t = await _db.Transactions.AsNoTracking()
            .Include(x => x.Account)
            .Include(x => x.Category)
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId && !x.IsDeleted, ct);

        if (t is null)
            return ServiceResult<TransactionDto>.Fail("NOT_FOUND", "Transaction not found.");

        return ServiceResult<TransactionDto>.Ok(Map(t));
    }

    public async Task<ServiceResult<TransactionDto>> CreateAsync(CreateTransactionRequestDto request, Guid userId, CancellationToken ct = default)
    {
        var v = ValidatePayload(request.Amount, request.Type, request.AccountId, request.CategoryId);
        if (v is not null)
            return ServiceResult<TransactionDto>.Fail(v.Value.Code, v.Value.Message);

        await using var dbTx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var account = await _db.Accounts.FirstOrDefaultAsync(a => a.Id == request.AccountId && !a.IsDeleted, ct);
            var category = await _db.Categories.FirstOrDefaultAsync(c => c.Id == request.CategoryId && !c.IsDeleted, ct);

            var aerr = ValidateAccess(account, category, userId);
            if (aerr is not null)
            {
                await dbTx.RollbackAsync(ct);
                return ServiceResult<TransactionDto>.Fail(aerr.Value.Code, aerr.Value.Message);
            }

            var entity = new Transaction
            {
                Id = Guid.NewGuid(),
                Amount = request.Amount,
                Type = request.Type,
                UserId = userId,
                AccountId = request.AccountId,
                CategoryId = request.CategoryId,
                TransactionDate = NormalizeUtc(request.TransactionDate),
                Location = request.Location,
                Note = request.Note,
                CreatedAt = DateTime.UtcNow
            };

            ApplyBalance(account!, entity.Type, entity.Amount);
            _db.Transactions.Add(entity);
            await _db.SaveChangesAsync(ct);
            await dbTx.CommitAsync(ct);

            await _db.Entry(entity).Reference(e => e.Account).LoadAsync(ct);
            await _db.Entry(entity).Reference(e => e.Category).LoadAsync(ct);
            return ServiceResult<TransactionDto>.Ok(Map(entity));
        }
        catch
        {
            await dbTx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<ServiceResult<TransactionDto>> UpdateAsync(Guid id, UpdateTransactionRequestDto request, Guid userId, CancellationToken ct = default)
    {
        var v = ValidatePayload(request.Amount, request.Type, request.AccountId, request.CategoryId);
        if (v is not null)
            return ServiceResult<TransactionDto>.Fail(v.Value.Code, v.Value.Message);

        await using var dbTx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var entity = await _db.Transactions
                .Include(t => t.Account)
                .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId && !t.IsDeleted, ct);

            if (entity is null)
            {
                await dbTx.RollbackAsync(ct);
                return ServiceResult<TransactionDto>.Fail("NOT_FOUND", "Transaction not found.");
            }

            var previousAccountId = entity.AccountId;
            ReverseBalance(entity.Account!, entity.Type, entity.Amount);

            var newAccount = await _db.Accounts.FirstOrDefaultAsync(a => a.Id == request.AccountId && !a.IsDeleted, ct);
            var category = await _db.Categories.FirstOrDefaultAsync(c => c.Id == request.CategoryId && !c.IsDeleted, ct);

            var aerr = ValidateAccess(newAccount, category, userId);
            if (aerr is not null)
            {
                await dbTx.RollbackAsync(ct);
                return ServiceResult<TransactionDto>.Fail(aerr.Value.Code, aerr.Value.Message);
            }

            entity.Amount = request.Amount;
            entity.Type = request.Type;
            entity.AccountId = request.AccountId;
            entity.CategoryId = request.CategoryId;
            entity.TransactionDate = NormalizeUtc(request.TransactionDate);
            entity.Location = request.Location;
            entity.Note = request.Note;

            Account accountForApply;
            if (entity.AccountId == previousAccountId)
                accountForApply = entity.Account!;
            else
                accountForApply = newAccount!;

            ApplyBalance(accountForApply, entity.Type, entity.Amount);
            await _db.SaveChangesAsync(ct);
            await dbTx.CommitAsync(ct);

            await _db.Entry(entity).Reference(e => e.Account).LoadAsync(ct);
            await _db.Entry(entity).Reference(e => e.Category).LoadAsync(ct);
            return ServiceResult<TransactionDto>.Ok(Map(entity));
        }
        catch
        {
            await dbTx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<ServiceResult<object>> SoftDeleteAsync(Guid id, Guid userId, CancellationToken ct = default)
    {
        await using var dbTx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var entity = await _db.Transactions
                .Include(t => t.Account)
                .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId && !t.IsDeleted, ct);

            if (entity is null)
            {
                await dbTx.RollbackAsync(ct);
                return ServiceResult<object>.Fail("NOT_FOUND", "Transaction not found.");
            }

            ReverseBalance(entity.Account!, entity.Type, entity.Amount);
            entity.IsDeleted = true;
            entity.DeletedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
            await dbTx.CommitAsync(ct);
            return ServiceResult<object>.Ok(new { message = "Transaction deleted." });
        }
        catch
        {
            await dbTx.RollbackAsync(ct);
            throw;
        }
    }

    private static DateTime NormalizeUtc(DateTime dt) =>
        dt.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(dt, DateTimeKind.Utc)
            : dt.ToUniversalTime();

    private static (string Code, string Message)? ValidatePayload(decimal amount, string type, Guid accountId, Guid categoryId)
    {
        if (amount <= 0)
            return ("VALIDATION_ERROR", "Amount must be greater than zero.");
        if (!TransactionTypes.IsValid(type))
            return ("VALIDATION_ERROR", "Type must be Income or Expense.");
        if (accountId == Guid.Empty || categoryId == Guid.Empty)
            return ("VALIDATION_ERROR", "Account and category are required.");
        return null;
    }

    private static (string Code, string Message)? ValidateAccess(Account? account, Category? category, Guid userId)
    {
        if (account is null)
            return ("VALIDATION_ERROR", "Account not found or inactive.");
        if (category is null)
            return ("VALIDATION_ERROR", "Category not found or inactive.");
        if (!account.IsSystem && account.UserId != userId)
            return ("FORBIDDEN", "You cannot use this account.");
        if (!category.IsSystem && category.UserId != userId)
            return ("FORBIDDEN", "You cannot use this category.");
        return null;
    }

    private static void ApplyBalance(Account account, string type, decimal amount) =>
        account.Balance += type == TransactionTypes.Income ? amount : -amount;

    private static void ReverseBalance(Account account, string type, decimal amount) =>
        account.Balance -= type == TransactionTypes.Income ? amount : -amount;

    private static TransactionDto Map(Transaction t) => new()
    {
        Id = t.Id,
        Amount = t.Amount,
        Type = t.Type,
        AccountId = t.AccountId,
        AccountName = t.Account.Name,
        CategoryId = t.CategoryId,
        CategoryName = t.Category.Name,
        TransactionDate = t.TransactionDate,
        Location = t.Location,
        Note = t.Note
    };
}
