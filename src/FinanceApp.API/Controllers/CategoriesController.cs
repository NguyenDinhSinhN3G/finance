using FinanceApp.Application.Abstractions;
using FinanceApp.Application.Dtos.Categories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinanceApp.API.Controllers;

[ApiController]
[Route("api/categories")]
[Authorize]
public class CategoriesController : ApiControllerBase
{
    private readonly ICategoryService _categories;

    public CategoriesController(ICategoryService categories) => _categories = categories;

    [HttpGet]
    public async Task<IActionResult> List([FromServices] ICurrentUser current, CancellationToken ct)
    {
        if (current.UserId is null)
            return Unauthorized();
        return FromResult(await _categories.ListAsync(current.UserId.Value, current.Role, ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, [FromServices] ICurrentUser current, CancellationToken ct)
    {
        if (current.UserId is null)
            return Unauthorized();
        return FromResult(await _categories.GetByIdAsync(id, current.UserId.Value, current.Role, ct));
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromServices] ICurrentUser current,
        [FromBody] CreateCategoryRequestDto request,
        CancellationToken ct)
    {
        if (current.UserId is null)
            return Unauthorized();
        return FromResult(await _categories.CreateAsync(request, current.UserId.Value, current.Role, ct));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromServices] ICurrentUser current,
        [FromBody] UpdateCategoryRequestDto request,
        CancellationToken ct)
    {
        if (current.UserId is null)
            return Unauthorized();
        return FromResult(await _categories.UpdateAsync(id, request, current.UserId.Value, current.Role, ct));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, [FromServices] ICurrentUser current, CancellationToken ct)
    {
        if (current.UserId is null)
            return Unauthorized();
        return FromResult(await _categories.SoftDeleteAsync(id, current.UserId.Value, current.Role, ct));
    }
}
