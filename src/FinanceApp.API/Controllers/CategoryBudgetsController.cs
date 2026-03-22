using FinanceApp.Application.Abstractions;
using FinanceApp.Application.Dtos.Budgets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinanceApp.API.Controllers;

[ApiController]
[Route("api/category-budgets")]
[Authorize]
public class CategoryBudgetsController : ApiControllerBase
{
    private readonly ICategoryBudgetService _budgets;

    public CategoryBudgetsController(ICategoryBudgetService budgets) => _budgets = budgets;

    [HttpGet]
    public async Task<IActionResult> List([FromServices] ICurrentUser current, CancellationToken ct)
    {
        if (current.UserId is null)
            return Unauthorized();
        return FromResult(await _budgets.ListAsync(current.UserId.Value, current.Role, ct));
    }

    [HttpPut("{categoryId:guid}")]
    public async Task<IActionResult> Upsert(
        Guid categoryId,
        [FromServices] ICurrentUser current,
        [FromBody] UpsertCategoryBudgetRequestDto request,
        CancellationToken ct)
    {
        if (current.UserId is null)
            return Unauthorized();
        return FromResult(await _budgets.UpsertAsync(current.UserId.Value, current.Role, categoryId, request, ct));
    }

    [HttpDelete("{categoryId:guid}")]
    public async Task<IActionResult> Delete(Guid categoryId, [FromServices] ICurrentUser current, CancellationToken ct)
    {
        if (current.UserId is null)
            return Unauthorized();
        return FromResult(await _budgets.DeleteAsync(current.UserId.Value, current.Role, categoryId, ct));
    }
}
