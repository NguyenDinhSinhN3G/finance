namespace FinanceApp.Application.Dtos.Budgets;

public class CategoryBudgetDto
{
    public Guid CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public decimal MonthlyExpenseLimit { get; set; }
}

public class UpsertCategoryBudgetRequestDto
{
    public decimal MonthlyExpenseLimit { get; set; }
}
