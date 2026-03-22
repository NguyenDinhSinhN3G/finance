namespace FinanceApp.Application.Dtos.Auth;

public class LoginRequestDto
{
    /// <summary>Username or email.</summary>
    public string UsernameOrEmail { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
