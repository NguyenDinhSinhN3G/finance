using FinanceApp.Application.Abstractions;
using FinanceApp.Application.Dtos.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinanceApp.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ApiControllerBase
{
    private readonly IAuthService _auth;

    public AuthController(IAuthService auth) => _auth = auth;

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterRequestDto request, CancellationToken ct) =>
        FromResult(await _auth.RegisterAsync(request, ct));

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request, CancellationToken ct) =>
        FromResult(await _auth.LoginAsync(request, ct));

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequestDto request, CancellationToken ct) =>
        FromResult(await _auth.RefreshAsync(request, ct));

    [HttpGet("profile")]
    [Authorize]
    public async Task<IActionResult> Profile([FromServices] ICurrentUser current, CancellationToken ct)
    {
        if (current.UserId is null)
            return Unauthorized();
        return FromResult(await _auth.GetProfileAsync(current.UserId.Value, ct));
    }

    [HttpPut("profile")]
    [Authorize]
    public async Task<IActionResult> UpdateProfile(
        [FromServices] ICurrentUser current,
        [FromBody] UpdateProfileRequestDto request,
        CancellationToken ct)
    {
        if (current.UserId is null)
            return Unauthorized();
        return FromResult(await _auth.UpdateProfileAsync(current.UserId.Value, request, ct));
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword(
        [FromServices] ICurrentUser current,
        [FromBody] ChangePasswordRequestDto request,
        CancellationToken ct)
    {
        if (current.UserId is null)
            return Unauthorized();
        return FromResult(await _auth.ChangePasswordAsync(current.UserId.Value, request, ct));
    }
}
