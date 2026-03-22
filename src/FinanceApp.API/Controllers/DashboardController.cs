using FinanceApp.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinanceApp.API.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize]
public class DashboardController : ApiControllerBase
{
    private readonly IReportService _reports;

    public DashboardController(IReportService reports) => _reports = reports;

    [HttpGet("summary")]
    public async Task<IActionResult> Summary([FromServices] ICurrentUser current, CancellationToken ct)
    {
        if (current.UserId is null)
            return Unauthorized();
        return FromResult(await _reports.GetDashboardAsync(current.UserId.Value, ct));
    }
}
