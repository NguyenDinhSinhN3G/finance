using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FinanceApp.Application.Abstractions;

namespace FinanceApp.API.Services;

public class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _http;

    public CurrentUser(IHttpContextAccessor http) => _http = http;

    public Guid? UserId
    {
        get
        {
            var user = _http.HttpContext?.User;
            if (user is null) return null;
            var sub =
                user.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? user.FindFirstValue(JwtRegisteredClaimNames.Sub)
                ?? user.FindFirstValue(JwtRegisteredClaimNames.NameId);
            return Guid.TryParse(sub, out var id) ? id : null;
        }
    }

    public string? Role => _http.HttpContext?.User?.FindFirstValue(ClaimTypes.Role);

    public bool IsAuthenticated => UserId.HasValue;
}
