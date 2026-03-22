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

    public async Task<ServiceResult<BudgetUsageReportDto>> GetBudgetUsageAsync(
        Guid userId,
        DateTime fromUtc,
        DateTime toUtc,
        string granularity,
        CancellationToken ct = default)
    {
        if (toUtc < fromUtc)
            return ServiceResult<BudgetUsageReportDto>.Fail("VALIDATION_ERROR", "End date must be on or after start date.");

        var g = ParseBudgetGranularity(granularity);
        if (g is null)
            return ServiceResult<BudgetUsageReportDto>.Fail("VALIDATION_ERROR", "granularity must be daily, weekly, or monthly.");

        var fromDay = fromUtc.Date;
        var toDay = toUtc.Date;

        var budgetRows = await _db.UserCategoryBudgets.AsNoTracking()
            .Include(b => b.Category)
            .Where(b => b.UserId == userId && !b.Category.IsDeleted)
            .ToListAsync(ct);

        var budgets = budgetRows
            .Where(b => b.Category.IsSystem || b.Category.UserId == userId)
            .ToList();

        if (budgets.Count == 0)
        {
            return ServiceResult<BudgetUsageReportDto>.Ok(new BudgetUsageReportDto
            {
                Granularity = BudgetGranularityLabel(g.Value),
                FromUtc = fromUtc,
                ToUtc = toUtc,
                Categories = Array.Empty<CategoryBudgetUsageDto>()
            });
        }

        var catIds = budgets.Select(b => b.CategoryId).ToHashSet();
        var expenseTxs = await _db.Transactions.AsNoTracking()
            .Where(t => t.UserId == userId && !t.IsDeleted
                && t.Type == TransactionTypes.Expense
                && catIds.Contains(t.CategoryId)
                && t.TransactionDate >= fromUtc && t.TransactionDate <= toUtc)
            .ToListAsync(ct);

        var bucketDefs = EnumerateBudgetBuckets(fromDay, toDay, g.Value);
        var categories = new List<CategoryBudgetUsageDto>();

        foreach (var b in budgets.OrderBy(x => x.Category.Name))
        {
            var limit = b.MonthlyExpenseLimit;
            var buckets = new List<BudgetUsageBucketDto>();

            foreach (var (start, endEx, key) in bucketDefs)
            {
                var spent = expenseTxs
                    .Where(t => t.CategoryId == b.CategoryId && t.TransactionDate >= start && t.TransactionDate < endEx)
                    .Sum(t => t.Amount);

                var allowance = SumAllowanceInBucket(start, endEx, fromDay, toDay, limit);
                var remaining = allowance - spent;
                decimal? pct = allowance > 0 ? Math.Round(spent / allowance * 100, 2) : null;

                buckets.Add(new BudgetUsageBucketDto
                {
                    Key = key,
                    PeriodStartUtc = start,
                    PeriodEndUtc = endEx.AddTicks(-1),
                    Expense = spent,
                    BudgetAllowance = allowance,
                    Remaining = remaining,
                    PercentUsed = pct
                });
            }

            categories.Add(new CategoryBudgetUsageDto
            {
                CategoryId = b.CategoryId,
                CategoryName = b.Category.Name,
                MonthlyExpenseLimit = limit,
                Buckets = buckets
            });
        }

        return ServiceResult<BudgetUsageReportDto>.Ok(new BudgetUsageReportDto
        {
            Granularity = BudgetGranularityLabel(g.Value),
            FromUtc = fromUtc,
            ToUtc = toUtc,
            Categories = categories
        });
    }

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

    private static ReportGranularity? ParseBudgetGranularity(string? granularity)
    {
        if (string.IsNullOrWhiteSpace(granularity)) return null;
        return granularity.Trim().ToLowerInvariant() switch
        {
            "daily" or "day" => ReportGranularity.Day,
            "weekly" or "week" => ReportGranularity.Week,
            "monthly" or "month" => ReportGranularity.Month,
            _ => null
        };
    }

    private static string BudgetGranularityLabel(ReportGranularity g) => g switch
    {
        ReportGranularity.Day => "daily",
        ReportGranularity.Week => "weekly",
        ReportGranularity.Month => "monthly",
        _ => "daily"
    };

    private static IReadOnlyList<(DateTime Start, DateTime EndExclusive, string Key)> EnumerateBudgetBuckets(
        DateTime fromDay,
        DateTime toDay,
        ReportGranularity g)
    {
        var list = new List<(DateTime, DateTime, string)>();
        if (g == ReportGranularity.Day)
        {
            for (var d = fromDay; d <= toDay; d = d.AddDays(1))
                list.Add((d, d.AddDays(1), d.ToString("yyyy-MM-dd")));
        }
        else if (g == ReportGranularity.Week)
        {
            var cursor = StartOfWeekUtc(fromDay);
            while (cursor <= toDay)
            {
                var start = cursor;
                var end = cursor.AddDays(7);
                list.Add((start, end, $"{start:yyyy-MM-dd}_week"));
                cursor = end;
            }
        }
        else
        {
            var cursor = new DateTime(fromDay.Year, fromDay.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var endMonth = new DateTime(toDay.Year, toDay.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            while (cursor <= endMonth)
            {
                var start = cursor;
                var end = cursor.AddMonths(1);
                list.Add((start, end, start.ToString("yyyy-MM")));
                cursor = end;
            }
        }

        return list;
    }

    private static decimal DailyShareForCalendarDay(DateTime dayUtc, decimal monthlyLimit) =>
        monthlyLimit / DateTime.DaysInMonth(dayUtc.Year, dayUtc.Month);

    /// <summary>Tổng phần hạn mức phân bổ theo ngày (tháng / số ngày trong tháng) cho các ngày dương lịch nằm trong bucket và trong khoảng báo cáo.</summary>
    private static decimal SumAllowanceInBucket(
        DateTime bucketStart,
        DateTime bucketEndExclusive,
        DateTime reportFromDay,
        DateTime reportToDay,
        decimal monthlyLimit)
    {
        decimal sum = 0;
        for (var d = bucketStart.Date; d < bucketEndExclusive.Date; d = d.AddDays(1))
        {
            if (d < reportFromDay || d > reportToDay) continue;
            sum += DailyShareForCalendarDay(d, monthlyLimit);
        }

        return decimal.Round(sum, 2, MidpointRounding.AwayFromZero);
    }

    private enum ReportGranularity
    {
        Day,
        Week,
        Month
    }
}
