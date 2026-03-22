namespace FinanceApp.Application.Common;

public class ServiceResult<T>
{
    public bool IsSuccess => Error is null;
    public T? Value { get; private init; }
    public ApiError? Error { get; private init; }

    public static ServiceResult<T> Ok(T value) => new() { Value = value };
    public static ServiceResult<T> Fail(string code, string message, IReadOnlyList<string>? details = null) =>
        new() { Error = new ApiError(code, message, details) };
    public static ServiceResult<T> Fail(ApiError error) => new() { Error = error };
}

public class ServiceResult
{
    public static ServiceResult<T> Ok<T>(T value) => ServiceResult<T>.Ok(value);
    public static ServiceResult<T> Fail<T>(string code, string message) => ServiceResult<T>.Fail(code, message);
}
