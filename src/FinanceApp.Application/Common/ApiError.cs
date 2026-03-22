namespace FinanceApp.Application.Common;

public record ApiError(string Code, string Message, IReadOnlyList<string>? Details = null);
