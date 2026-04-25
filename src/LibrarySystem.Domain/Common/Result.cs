namespace LibrarySystem.Domain.Common;

/// <summary>
/// Result Pattern — بديل آمن لـ Exceptions في حالات الفشل المتوقعة.
/// بدلاً من throw new Exception() نرجع Result.Failure(error).
/// </summary>
public class Result<T>
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public T?   Value     { get; }
    public AppError? Error { get; }

    private Result(T value)
    {
        IsSuccess = true;
        Value     = value;
    }

    private Result(AppError error)
    {
        IsSuccess = false;
        Error     = error;
    }

    public static Result<T> Success(T value)      => new(value);
    public static Result<T> Failure(AppError error) => new(error);

    // Implicit conversions for convenience
    public static implicit operator Result<T>(T value)       => Success(value);
    public static implicit operator Result<T>(AppError error) => Failure(error);
}

/// <summary>
/// للعمليات التي لا ترجع قيمة (void operations)
/// </summary>
public class Result
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public AppError? Error { get; }

    private Result(bool success, AppError? error = null)
    {
        IsSuccess = success;
        Error     = error;
    }

    public static Result Success()                  => new(true);
    public static Result Failure(AppError error)    => new(false, error);
    public static implicit operator Result(AppError error) => Failure(error);
}
