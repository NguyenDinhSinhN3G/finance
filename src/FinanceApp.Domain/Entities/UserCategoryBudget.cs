namespace FinanceApp.Domain.Entities;

/// <summary>Hạn mức chi (expense) theo tháng dương lịch (UTC) cho từng danh mục của user.</summary>
public class UserCategoryBudget
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid CategoryId { get; set; }
    public decimal MonthlyExpenseLimit { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public User User { get; set; } = null!;
    public Category Category { get; set; } = null!;
}
