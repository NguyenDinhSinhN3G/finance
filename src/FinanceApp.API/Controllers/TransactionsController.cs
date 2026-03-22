using FinanceApp.Application.Abstractions;
using FinanceApp.Application.Dtos.Transactions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinanceApp.API.Controllers;

[ApiController]
[Route("api/transactions")]
[Authorize]
public class TransactionsController : ApiControllerBase
{
    private readonly ITransactionService _transactions;

    public TransactionsController(ITransactionService transactions) => _transactions = transactions;

    [HttpGet]
    public async Task<IActionResult> List(
        [FromServices] ICurrentUser current,
        [FromQuery] TransactionQueryDto query,
        CancellationToken ct)
    {
        if (current.UserId is null)
            return Unauthorized();
        return FromResult(await _transactions.ListAsync(current.UserId.Value, query, ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, [FromServices] ICurrentUser current, CancellationToken ct)
    {
        if (current.UserId is null)
            return Unauthorized();
        return FromResult(await _transactions.GetByIdAsync(id, current.UserId.Value, ct));
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromServices] ICurrentUser current,
        [FromBody] CreateTransactionRequestDto request,
        CancellationToken ct)
    {
        if (current.UserId is null)
            return Unauthorized();
        return FromResult(await _transactions.CreateAsync(request, current.UserId.Value, ct));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromServices] ICurrentUser current,
        [FromBody] UpdateTransactionRequestDto request,
        CancellationToken ct)
    {
        if (current.UserId is null)
            return Unauthorized();
        return FromResult(await _transactions.UpdateAsync(id, request, current.UserId.Value, ct));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, [FromServices] ICurrentUser current, CancellationToken ct)
    {
        if (current.UserId is null)
            return Unauthorized();
        return FromResult(await _transactions.SoftDeleteAsync(id, current.UserId.Value, ct));
    }
}
