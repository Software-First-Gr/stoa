using System.Diagnostics.CodeAnalysis;

namespace StoaApp.Common.Results;

/// <summary>
/// Lets generic code (the validation behavior) build a failed result without knowing the concrete type.
/// </summary>
public interface IResultFactory<out TSelf>
{
    static abstract TSelf Failure(Error error);
}

/// <summary>
/// The outcome of an operation that returns nothing. Business rules fail with a <see cref="Result"/>, not an exception:
/// a refused booking is an expected answer, and expected answers should not cost a stack trace.
/// </summary>
public class Result : IResultFactory<Result>
{
    protected Result(Error? error) => Error = error;

    public Error? Error { get; }

    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;

    public static Result Success() => new(null);

    public static Result Failure(Error error) => new(error);

    public static implicit operator Result(Error error) => Failure(error);
}

/// <summary>
/// The outcome of an operation that returns a value on success.
/// </summary>
public sealed class Result<T> : Result, IResultFactory<Result<T>>
{
    private readonly T? _value;

    private Result(T value) : base(null) => _value = value;

    private Result(Error error) : base(error) { }

    /// <summary>The value. Reading it from a failed result is a bug, so it throws.</summary>
    public T Value => IsSuccess ? _value! : throw new InvalidOperationException($"No value: the result failed with '{Error!.Code}'.");

    public static Result<T> Success(T value) => new(value);

    public static new Result<T> Failure(Error error) => new(error);

    public static implicit operator Result<T>(T value) => Success(value);

    public static implicit operator Result<T>(Error error) => Failure(error);
}
