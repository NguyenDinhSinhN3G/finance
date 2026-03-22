using FinanceApp.Application.Abstractions;
using FinanceApp.Application.Dtos.Accounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinanceApp.API.Controllers;

[ApiController]
[Route("api/accounts")]
[Authorize]
public class AccountsController : ApiControllerBase
{
    private readonly IAccountService _accounts;

    public AccountsController(IAccountService accounts) => _accounts = accounts;

    [HttpGet]
    public async Task<IActionResult> List([FromServices] ICurrentUser current, CancellationToken ct)
    {
        if (current.UserId is null)
            return Unauthorized();
        return FromResult(await _accounts.ListAsync(current.UserId.Value, ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, [FromServices] ICurrentUser current, CancellationToken ct)
    {
        if (current.UserId is null)
            return Unauthorized();
        return FromResult(await _accounts.GetByIdAsync(id, current.UserId.Value, ct));
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromServices] ICurrentUser current,
        [FromBody] CreateAccountRequestDto request,
        CancellationToken ct)
    {
        if (current.UserId is null)
            return Unauthorized();
        return FromResult(await _accounts.CreateAsync(request, current.UserId.Value, ct));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromServices] ICurrentUser current,
        [FromBody] UpdateAccountRequestDto request,
        CancellationToken ct)
    {
        if (current.UserId is null)
            return Unauthorized();
        return FromResult(await _accounts.UpdateAsync(id, request, current.UserId.Value, ct));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, [FromServices] ICurrentUser current, CancellationToken ct)
    {
        if (current.UserId is null)
            return Unauthorized();
        return FromResult(await _accounts.SoftDeleteAsync(id, current.UserId.Value, ct));
    }
}
