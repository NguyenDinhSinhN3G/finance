using FinanceApp.Application.Dtos.Accounts;

namespace FinanceApp.Application.Dtos.Reports;

public class ReportResponseDto
{
    public decimal TotalIncome { get; set; }
    public decimal TotalExpense { get; set; }
    public decimal Net { get; set; }
    public IReadOnlyList<BucketDto> Buckets { get; set; } = Array.Empty<BucketDto>();
    public IReadOnlyList<CategoryBreakdownDto> ByCategory { get; set; } = Array.Empty<CategoryBreakdownDto>();
    public IReadOnlyList<AccountBreakdownDto> ByAccount { get; set; } = Array.Empty<AccountBreakdownDto>();
    /// <summary>Sum of current wallet balances at report load (not period-specific).</summary>
    public decimal TotalWalletBalance { get; set; }
    public IReadOnlyList<AccountDto> WalletBalances { get; set; } = Array.Empty<AccountDto>();
}

public class BucketDto
{
    public string Key { get; set; } = string.Empty;
    public DateTime PeriodStartUtc { get; set; }
    public DateTime PeriodEndUtc { get; set; }
    public decimal Income { get; set; }
    public decimal Expense { get; set; }
}

public class CategoryBreakdownDto
{
    public Guid CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public decimal Income { get; set; }
    public decimal Expense { get; set; }
}

public class AccountBreakdownDto
{
    public Guid AccountId { get; set; }
    public string AccountName { get; set; } = string.Empty;
    public decimal Income { get; set; }
    public decimal Expense { get; set; }
}
