namespace PGMS.Shared.Result;

/// <summary>
/// Represents the outcome of an operation without a return value.
/// Follows the Railway-Oriented Programming pattern.
/// Controllers should never throw exceptions for expected failures — use Result instead.
/// </summary>
public sealed class Result
{
    private Result(bool isSuccess, string? error = null)
    {
        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public string? Error { get; }

    public static Result Success() => new(true);
    public static Result Failure(string error) => new(false, error);

    public static implicit operator Result(string error) => Failure(error);
}

/// <summary>
/// Represents the outcome of an operation that produces a value.
/// </summary>
/// <typeparam name="TValue">The type of the returned value on success.</typeparam>
public sealed class Result<TValue>
{
    private Result(bool isSuccess, TValue? value, string? error = null)
    {
        IsSuccess = isSuccess;
        Value = value;
        Error = error;
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public TValue? Value { get; }
    public string? Error { get; }

    public static Result<TValue> Success(TValue value) => new(true, value);
    public static Result<TValue> Failure(string error) => new(false, default, error);

    public static implicit operator Result<TValue>(TValue value) => Success(value);
    public static implicit operator Result<TValue>(string error) => Failure(error);

    /// <summary>Unwraps the value or throws if this is a failure result.</summary>
    public TValue GetValueOrThrow()
    {
        if (IsFailure)
            throw new InvalidOperationException($"Cannot get value from a failed result. Error: {Error}");
        return Value!;
    }
}
