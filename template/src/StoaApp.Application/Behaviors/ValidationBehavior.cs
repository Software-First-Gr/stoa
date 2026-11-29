using FluentValidation;
using StoaApp.Common.Results;
using Switchboard;

namespace StoaApp.Application.Behaviors;

/// <summary>
/// Runs every validator for the request before its handler, and turns failures into a validation <see cref="Error"/>
/// instead of an exception. Handlers can then trust their input's shape and spend their lines on business rules.
/// </summary>
/// <remarks>
/// Constrained on the response, not the request: every request in this app returns a result, and Switchboard's
/// startup validation reports any request this behavior would silently skip.
/// </remarks>
public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : IResultFactory<TResponse>
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var failures = new List<FluentValidation.Results.ValidationFailure>();
        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync(request, cancellationToken);
            failures.AddRange(result.Errors);
        }

        if (failures.Count == 0) return await next(cancellationToken);

        var details = failures
            .GroupBy(f => f.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(f => f.ErrorMessage).Distinct().ToArray());
        return TResponse.Failure(Error.Validation(details));
    }
}
