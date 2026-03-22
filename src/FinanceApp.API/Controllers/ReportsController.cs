using FinanceApp.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinanceApp.API.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize]
public class ReportsController : ApiControllerBase
{
    private readonly IReportService _reports;

    public ReportsController(IReportService reports) => _reports = reports;

    [HttpGet("daily")]
    public async Task<IActionResult> Daily(
        [FromServices] ICurrentUser current,
        [FromQuery] DateTime from,
        [FromQuery] DateTime to,
        CancellationToken ct)
    {
        if (current.UserId is null)
            return Unauthorized();
        var fromUtc = Normalize(from);
        var toUtc = NormalizeEnd(to);
        return FromResult(await _reports.GetDailyAsync(current.UserId.Value, fromUtc, toUtc, ct));
    }

    [HttpGet("weekly")]
    public async Task<IActionResult> Weekly(
        [FromServices] ICurrentUser current,
        [FromQuery] DateTime from,
        [FromQuery] DateTime to,
        CancellationToken ct)
    {
        if (current.UserId is null)
            return Unauthorized();
        var fromUtc = Normalize(from);
        var toUtc = NormalizeEnd(to);
        return FromResult(await _reports.GetWeeklyAsync(current.UserId.Value, fromUtc, toUtc, ct));
    }

    [HttpGet("monthly")]
    public async Task<IActionResult> Monthly(
        [FromServices] ICurrentUser current,
        [FromQuery] DateTime from,
        [FromQuery] DateTime to,
        CancellationToken ct)
    {
        if (current.UserId is null)
            return Unauthorized();
        var fromUtc = Normalize(from);
        var toUtc = NormalizeEnd(to);
        return FromResult(await _reports.GetMonthlyAsync(current.UserId.Value, fromUtc, toUtc, ct));
    }

    [HttpGet("budget-usage")]
    public async Task<IActionResult> BudgetUsage(
        [FromServices] ICurrentUser current,
        [FromQuery] DateTime from,
        [FromQuery] DateTime to,
        [FromQuery] string granularity,
        CancellationToken ct)
    {
        if (current.UserId is null)
            return Unauthorized();
        var fromUtc = Normalize(from);
        var toUtc = NormalizeEnd(to);
        return FromResult(await _reports.GetBudgetUsageAsync(current.UserId.Value, fromUtc, toUtc, granularity, ct));
    }

    private static DateTime Normalize(DateTime d) =>
        d.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(d, DateTimeKind.Utc) : d.ToUniversalTime();

    private static DateTime NormalizeEnd(DateTime d)
    {
        var u = Normalize(d);
        return u.Date.AddDays(1).AddTicks(-1);
    }
}
