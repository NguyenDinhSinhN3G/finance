using FinanceApp.Domain.Common;

namespace FinanceApp.Domain.Entities;

public class User
{
    public Guid Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = Roles.User;

    public string? RefreshToken { get; set; }
    public DateTime? RefreshTokenExpiresUtc { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
