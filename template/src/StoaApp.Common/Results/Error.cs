namespace StoaApp.Common.Results;

/// <summary>
/// What went wrong, in terms the caller can act on. The <see cref="Kind"/> decides the HTTP status at the edge,
/// so handlers never need to know about HTTP.
/// </summary>
public sealed record Error(string Code, string Message, EnErrorKind Kind, IReadOnlyDictionary<string, string[]>? Details = null)
{
    public static Error Validation(IReadOnlyDictionary<string, string[]> details) =>
        new("validation", "One or more fields are not valid.", EnErrorKind.Validation, details);

    public static Error Validation(string code, string message) => new(code, message, EnErrorKind.Validation);

    public static Error NotFound(string code, string message) => new(code, message, EnErrorKind.NotFound);

    public static Error Conflict(string code, string message) => new(code, message, EnErrorKind.Conflict);

    public static Error Forbidden(string code, string message) => new(code, message, EnErrorKind.Forbidden);

    public static Error Unauthorized(string code, string message) => new(code, message, EnErrorKind.Unauthorized);
}

public enum EnErrorKind
{
    Validation,
    NotFound,
    Conflict,
    Forbidden,
    Unauthorized,
}
