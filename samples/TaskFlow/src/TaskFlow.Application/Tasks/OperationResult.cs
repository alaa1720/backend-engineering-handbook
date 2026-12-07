namespace TaskFlow.Application.Tasks;

public sealed record OperationResult<T>(T? Value, string? Error, string? ErrorCode)
{
    public bool IsSuccess => Error is null;

    public static OperationResult<T> Success(T value) =>
        new(value, null, null);

    public static OperationResult<T> Failure(string code, string error) =>
        new(default, error, code);
}
