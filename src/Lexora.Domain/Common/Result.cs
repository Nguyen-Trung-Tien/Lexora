namespace Lexora.Domain.Common;

/// <summary>
/// Non-throwing functional result wrapper for v2.0 service boundaries (ADR-0006).
/// </summary>
public readonly struct Result<T>
{
    private readonly T? _value;
    private readonly AppError? _error;

    private Result(T value)
    {
        IsSuccess = true;
        _value = value;
        _error = null;
    }

    private Result(AppError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        IsSuccess = false;
        _value = default;
        _error = error;
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException($"Cannot access Value on a failed Result ({_error?.Code}).");

    public AppError Error => !IsSuccess
        ? _error!
        : throw new InvalidOperationException("Cannot access Error on a successful Result.");

    public static Result<T> Success(T value) => new(value);
    public static Result<T> Failure(AppError error) => new(error);

    public TResult Match<TResult>(Func<T, TResult> onSuccess, Func<AppError, TResult> onFailure)
        => IsSuccess ? onSuccess(_value!) : onFailure(_error!);
}

/// <summary>
/// Non-generic Result for void-returning operations.
/// </summary>
public readonly struct Result
{
    private readonly AppError? _error;

    private Result(bool isSuccess, AppError? error)
    {
        IsSuccess = isSuccess;
        _error = error;
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;

    public AppError Error => !IsSuccess
        ? _error!
        : throw new InvalidOperationException("Cannot access Error on a successful Result.");

    public static Result Success() => new(true, null);
    public static Result Failure(AppError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new(false, error);
    }

    public TResult Match<TResult>(Func<TResult> onSuccess, Func<AppError, TResult> onFailure)
        => IsSuccess ? onSuccess() : onFailure(_error!);
}

/// <summary>
/// Typed two-parameter functional result wrapper Result&lt;T, TError&gt; (Phase 2).
/// </summary>
public readonly struct Result<T, TError>
{
    private readonly T? _value;
    private readonly TError? _error;

    private Result(T value)
    {
        IsSuccess = true;
        _value = value;
        _error = default;
    }

    private Result(TError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        IsSuccess = false;
        _value = default;
        _error = error;
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException($"Cannot access Value on a failed Result ({_error}).");

    public TError Error => !IsSuccess
        ? _error!
        : throw new InvalidOperationException("Cannot access Error on a successful Result.");

    public static Result<T, TError> Success(T value) => new(value);
    public static Result<T, TError> Failure(TError error) => new(error);

    public TResult Match<TResult>(Func<T, TResult> onSuccess, Func<TError, TResult> onFailure)
        => IsSuccess ? onSuccess(_value!) : onFailure(_error!);

    public Result<TNext, TError> Map<TNext>(Func<T, TNext> mapper)
        => IsSuccess ? Result<TNext, TError>.Success(mapper(_value!)) : Result<TNext, TError>.Failure(_error!);
}
