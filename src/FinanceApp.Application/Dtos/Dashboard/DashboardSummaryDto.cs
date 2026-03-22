using FinanceApp.Application.Dtos.Accounts;

namespace FinanceApp.Application.Dtos.Dashboard;

public class DashboardSummaryDto
{
    public decimal TodayIncome { get; set; }
    public decimal TodayExpense { get; set; }
    public decimal WeekIncome { get; set; }
    public decimal WeekExpense { get; set; }
    /// <summary>Sum of current balances of all wallets the user may use (system + own).</summary>
    public decimal TotalBalance { get; set; }
    public bool HasNegativeBalance { get; set; }
    /// <summary>Current balance per wallet (same scope as TotalBalance).</summary>
    public IReadOnlyList<AccountDto> WalletBalances { get; set; } = Array.Empty<AccountDto>();
}
