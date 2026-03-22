using FinanceApp.Application.Abstractions;
using FinanceApp.Application.Common;
using FinanceApp.Application.Dtos.Accounts;
using FinanceApp.Application.Dtos.Dashboard;
using FinanceApp.Application.Dtos.Reports;
using FinanceApp.Domain.Common;
using FinanceApp.Domain.Entities;
using FinanceApp.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Infrastructure.Services;

public class ReportService : IReportService
{
    private readonly AppDbContext _db;

    public ReportService(AppDbContext db) => _db = db;

    public Task<ServiceResult<ReportResponseDto>> GetDailyAsync(Guid userId, DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) =>
        BuildReportAsync(userId, fromUtc, toUtc, ReportGranularity.Day, ct);

    public Task<ServiceResult<ReportResponseDto>> GetWeeklyAsync(Guid userId, DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) =>
        BuildReportAsync(userId, fromUtc, toUtc, ReportGranularity.Week, ct);

    public Task<ServiceResult<ReportResponseDto>> GetMonthlyAsync(Guid userId, DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) =>
        BuildReportAsync(userId, fromUtc, toUtc, ReportGranularity.Month, ct);

    public async Task<ServiceResult<DashboardSummaryDto>> GetDashboardAsync(Guid userId, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var todayStart = now.Date;
        var todayEnd = todayStart.AddDays(1);

        var weekStart = StartOfWeekUtc(todayStart);

        var txs = await _db.Transactions.AsNoTracking()
            .Where(t => t.UserId == userId && !t.IsDeleted)
            .ToListAsync(ct);

        var todayTx = txs.Where(t => t.TransactionDate >= todayStart && t.TransactionDate < todayEnd).ToList();
        var weekTx = txs.Where(t => t.TransactionDate >= weekStart && t.TransactionDate < todayEnd).ToList();

        var accounts = await _db.Accounts.AsNoTracking()
            .Where(a => !a.IsDeleted && (a.IsSystem || a.UserId == userId))
            .ToListAsync(ct);

        var totalBalance = accounts.Sum(a => a.Balance);
        var anyNegativeAccount = accounts.Any(a => a.Balance < 0);
        var walletRows = accounts
            .OrderBy(a => a.IsSystem ? 0 : 1)
            .ThenBy(a => a.Name)
            .Select(MapAccount)
            .ToList();

        return ServiceResult<DashboardSummaryDto>.Ok(new DashboardSummaryDto
        {
            TodayIncome = SumType(todayTx, TransactionTypes.Income),
            TodayExpense = SumType(todayTx, TransactionTypes.Expense),
            WeekIncome = SumType(weekTx, TransactionTypes.Income),
            WeekExpense = SumType(weekTx, TransactionTypes.Expense),
            TotalBalance = totalBalance,
            HasNegativeBalance = totalBalance < 0 || anyNegativeAccount,
            WalletBalances = walletRows
        });
    }

    private async Task<ServiceResult<ReportResponseDto>> BuildReportAsync(
        Guid userId,
        DateTime fromUtc,
        DateTime toUtc,
        ReportGranularity granularity,
        CancellationToken ct)
    {
        if (toUtc < fromUtc)
            return ServiceResult<ReportResponseDto>.Fail("VALIDATION_ERROR", "End date must be on or after start date.");

        var balanceAccounts = await _db.Accounts.AsNoTracking()
            .Where(a => !a.IsDeleted && (a.IsSystem || a.UserId == userId))
            .OrderBy(a => a.IsSystem ? 0 : 1)
            .ThenBy(a => a.Name)
            .ToListAsync(ct);
        var walletBalances = balanceAccounts.Select(MapAccount).ToList();
        var totalWalletBalance = walletBalances.Sum(a => a.Balance);

        var txs = await _db.Transactions.AsNoTracking()
            .Include(t => t.Category)
            .Include(t => t.Account)
            .Where(t => t.UserId == userId && !t.IsDeleted
                && t.TransactionDate >= fromUtc && t.TransactionDate <= toUtc)
            .ToListAsync(ct);

        var totalIncome = SumType(txs, TransactionTypes.Income);
        var totalExpense = SumType(txs, TransactionTypes.Expense);

        var buckets = BuildBuckets(txs, fromUtc, toUtc, granularity);
        var byCategory = txs
            .GroupBy(t => new { t.CategoryId, Name = t.Category.Name })
            .Select(g => new CategoryBreakdownDto
            {
                CategoryId = g.Key.CategoryId,
                CategoryName = g.Key.Name,
                Income = g.Where(x => x.Type == TransactionTypes.Income).Sum(x => x.Amount),
                Expense = g.Where(x => x.Type == TransactionTypes.Expense).Sum(x => x.Amount)
            })
            .OrderByDescending(x => x.Income + x.Expense)
            .ToList();

        var byAccount = txs
            .GroupBy(t => new { t.AccountId, Name = t.Account.Name })
            .Select(g => new AccountBreakdownDto
            {
                AccountId = g.Key.AccountId,
                AccountName = g.Key.Name,
                Income = g.Where(x => x.Type == TransactionTypes.Income).Sum(x => x.Amount),
                Expense = g.Where(x => x.Type == TransactionTypes.Expense).Sum(x => x.Amount)
            })
            .OrderByDescending(x => x.Income + x.Expense)
            .ToList();

        return ServiceResult<ReportResponseDto>.Ok(new ReportResponseDto
        {
            TotalIncome = totalIncome,
            TotalExpense = totalExpense,
            Net = totalIncome - totalExpense,
            Buckets = buckets,
            ByCategory = byCategory,
            ByAccount = byAccount,
            TotalWalletBalance = totalWalletBalance,
            WalletBalances = walletBalances
        });
    }

    private static AccountDto MapAccount(Account a) => new()
    {
        Id = a.Id,
        Name = a.Name,
        Balance = a.Balance,
        UserId = a.UserId,
        IsSystem = a.IsSystem
    };

    private static IReadOnlyList<BucketDto> BuildBuckets(
        List<Transaction> txs,
        DateTime fromUtc,
        DateTime toUtc,
        ReportGranularity g)
    {
        var list = new List<BucketDto>();
        if (g == ReportGranularity.Day)
        {
            for (var d = fromUtc.Date; d <= toUtc.Date; d = d.AddDays(1))
            {
                var start = d;
                var end = d.AddDays(1);
                var slice = txs.Where(t => t.TransactionDate >= start && t.TransactionDate < end).ToList();
                list.Add(new BucketDto
                {
                    Key = start.ToString("yyyy-MM-dd"),
                    PeriodStartUtc = start,
                    PeriodEndUtc = end.AddTicks(-1),
                    Income = SumType(slice, TransactionTypes.Income),
                    Expense = SumType(slice, TransactionTypes.Expense)
                });
            }
        }
        else if (g == ReportGranularity.Week)
        {
            var cursor = StartOfWeekUtc(fromUtc.Date);
            while (cursor <= toUtc.Date)
            {
                var start = cursor;
                var end = cursor.AddDays(7);
                var slice = txs.Where(t => t.TransactionDate >= start && t.TransactionDate < end).ToList();
                list.Add(new BucketDto
                {
                    Key = $"{start:yyyy-MM-dd}_week",
                    PeriodStartUtc = start,
                    PeriodEndUtc = end.AddTicks(-1),
                    Income = SumType(slice, TransactionTypes.Income),
                    Expense = SumType(slice, TransactionTypes.Expense)
                });
                cursor = end;
            }
        }
        else
        {
            var cursor = new DateTime(fromUtc.Year, fromUtc.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var endMonth = new DateTime(toUtc.Year, toUtc.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            while (cursor <= endMonth)
            {
                var start = cursor;
                var end = cursor.AddMonths(1);
                var slice = txs.Where(t => t.TransactionDate >= start && t.TransactionDate < end).ToList();
                list.Add(new BucketDto
                {
                    Key = start.ToString("yyyy-MM"),
                    PeriodStartUtc = start,
                    PeriodEndUtc = end.AddTicks(-1),
                    Income = SumType(slice, TransactionTypes.Income),
                    Expense = SumType(slice, TransactionTypes.Expense)
                });
                cursor = end;
            }
        }

        return list;
    }

    private static decimal SumType(IEnumerable<Transaction> txs, string type) =>
        txs.Where(t => t.Type == type).Sum(t => t.Amount);

    private static DateTime StartOfWeekUtc(DateTime dateUtc)
    {
        var days = ((int)dateUtc.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
        return dateUtc.AddDays(-days);
    }

    private enum ReportGranularity
    {
        Day,
        Week,
        Month
    }
}
