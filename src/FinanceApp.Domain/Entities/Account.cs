namespace FinanceApp.Domain.Entities;

public class Account
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    /// <summary>Null when <see cref="IsSystem"/> is true (shared system wallet).</summary>
    public Guid? UserId { get; set; }
    public bool IsSystem { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public User? User { get; set; }
}
