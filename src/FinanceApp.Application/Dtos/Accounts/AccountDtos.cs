namespace FinanceApp.Application.Dtos.Accounts;

public class AccountDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public Guid? UserId { get; set; }
    public bool IsSystem { get; set; }
}

public class CreateAccountRequestDto
{
    public string Name { get; set; } = string.Empty;
}

public class UpdateAccountRequestDto
{
    public string Name { get; set; } = string.Empty;
}
