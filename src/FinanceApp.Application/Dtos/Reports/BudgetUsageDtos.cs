namespace FinanceApp.Application.Dtos.Reports;

public class BudgetUsageReportDto
{
    public string Granularity { get; set; } = string.Empty;
    public DateTime FromUtc { get; set; }
    public DateTime ToUtc { get; set; }
    public IReadOnlyList<CategoryBudgetUsageDto> Categories { get; set; } = Array.Empty<CategoryBudgetUsageDto>();
}

public class CategoryBudgetUsageDto
{
    public Guid CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public decimal MonthlyExpenseLimit { get; set; }
    public IReadOnlyList<BudgetUsageBucketDto> Buckets { get; set; } = Array.Empty<BudgetUsageBucketDto>();
}

public class BudgetUsageBucketDto
{
    public string Key { get; set; } = string.Empty;
    public DateTime PeriodStartUtc { get; set; }
    public DateTime PeriodEndUtc { get; set; }
    /// <summary>Chi trong bucket (chỉ giao dịch Expense).</summary>
    public decimal Expense { get; set; }
    /// <summary>Hạn mức phân bổ cho bucket (tháng = hạn tháng; ngày = tháng/số ngày; tuần = tổng phần ngày).</summary>
    public decimal BudgetAllowance { get; set; }
    public decimal Remaining { get; set; }
    /// <summary>Expense/BudgetAllowance * 100 khi allowance &gt; 0.</summary>
    public decimal? PercentUsed { get; set; }
}
