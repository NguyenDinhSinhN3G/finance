using FinanceApp.Application.Common;
using FinanceApp.Application.Dtos.Dashboard;
using FinanceApp.Application.Dtos.Reports;

namespace FinanceApp.Application.Abstractions;

public interface IReportService
{
    Task<ServiceResult<ReportResponseDto>> GetDailyAsync(Guid userId, DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);
    Task<ServiceResult<ReportResponseDto>> GetWeeklyAsync(Guid userId, DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);
    Task<ServiceResult<ReportResponseDto>> GetMonthlyAsync(Guid userId, DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);
    Task<ServiceResult<DashboardSummaryDto>> GetDashboardAsync(Guid userId, CancellationToken ct = default);
    Task<ServiceResult<BudgetUsageReportDto>> GetBudgetUsageAsync(Guid userId, DateTime fromUtc, DateTime toUtc, string granularity, CancellationToken ct = default);
}
