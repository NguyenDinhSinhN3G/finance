namespace FinanceApp.Domain.Common;

public static class TransactionTypes
{
    public const string Income = "Income";
    public const string Expense = "Expense";

    public static bool IsValid(string? type) =>
        type == Income || type == Expense;
}
