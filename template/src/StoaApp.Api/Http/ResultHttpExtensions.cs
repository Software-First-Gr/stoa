using StoaApp.Common.Results;

namespace StoaApp.Api.Http;

/// <summary>
/// The one place that turns an <see cref="Error"/> into an HTTP status. Endpoints stay one line each,
/// and every endpoint answers errors in the same ProblemDetails shape.
/// </summary>
internal static class ResultHttpExtensions
{
    public static IResult ToHttp(this Result result) =>
        result.IsSuccess ? Results.NoContent() : result.Error.ToProblem();

    public static IResult ToHttp<T>(this Result<T> result) =>
        result.IsSuccess ? Results.Ok(result.Value) : result.Error.ToProblem();

    public static IResult ToCreated<T>(this Result<T> result, Func<T, string> location) =>
        result.IsSuccess ? Results.Created(location(result.Value), result.Value) : result.Error.ToProblem();

    private static IResult ToProblem(this Error error)
    {
        if (error.Kind == EnErrorKind.Validation && error.Details is { } details)
            return Results.ValidationProblem(details.ToDictionary(d => d.Key, d => d.Value), title: error.Message,
                extensions: new Dictionary<string, object?> { ["code"] = error.Code });

        var status = error.Kind switch
        {
            EnErrorKind.Validation => StatusCodes.Status400BadRequest,
            EnErrorKind.NotFound => StatusCodes.Status404NotFound,
            EnErrorKind.Conflict => StatusCodes.Status409Conflict,
            EnErrorKind.Forbidden => StatusCodes.Status403Forbidden,
            EnErrorKind.Unauthorized => StatusCodes.Status401Unauthorized,
            _ => StatusCodes.Status500InternalServerError,
        };
        return Results.Problem(title: error.Message, statusCode: status, extensions: new Dictionary<string, object?> { ["code"] = error.Code });
    }
}
