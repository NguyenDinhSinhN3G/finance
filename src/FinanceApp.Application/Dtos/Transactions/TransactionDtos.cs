namespace FinanceApp.Application.Dtos.Transactions;

public class TransactionDto
{
    public Guid Id { get; set; }
    public decimal Amount { get; set; }
    public string Type { get; set; } = string.Empty;
    public Guid AccountId { get; set; }
    public string AccountName { get; set; } = string.Empty;
    public Guid CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public DateTime TransactionDate { get; set; }
    public string? Location { get; set; }
    public string? Note { get; set; }
}

public class CreateTransactionRequestDto
{
    public decimal Amount { get; set; }
    public string Type { get; set; } = string.Empty;
    public Guid AccountId { get; set; }
    public Guid CategoryId { get; set; }
    public DateTime TransactionDate { get; set; }
    public string? Location { get; set; }
    public string? Note { get; set; }
}

public class UpdateTransactionRequestDto
{
    public decimal Amount { get; set; }
    public string Type { get; set; } = string.Empty;
    public Guid AccountId { get; set; }
    public Guid CategoryId { get; set; }
    public DateTime TransactionDate { get; set; }
    public string? Location { get; set; }
    public string? Note { get; set; }
}

public class TransactionQueryDto
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public DateTime? FromUtc { get; set; }
    public DateTime? ToUtc { get; set; }
    public Guid? AccountId { get; set; }
    public Guid? CategoryId { get; set; }
    public string? Type { get; set; }
    /// <summary>Case-insensitive match on note, location, category name, account name.</summary>
    public string? Search { get; set; }
}
