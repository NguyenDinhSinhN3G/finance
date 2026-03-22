namespace FinanceApp.Application.Dtos.Auth;

public class UpdateProfileRequestDto
{
    public string FullName { get; set; } = string.Empty;
    public string? Phone { get; set; }
}
