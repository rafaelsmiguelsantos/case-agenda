using Agenda.Application.Common.Exceptions;
using FluentValidation;
using MediatR;

namespace Agenda.Application.Abstractions.Behaviors;

/// <summary>
/// Runs every FluentValidation validator registered for the incoming request
/// before the handler is reached, so handlers only ever see well formed input.
/// </summary>
public sealed class ValidationBehavior<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var applicable = validators.ToArray();

        if (applicable.Length == 0)
        {
            return await next(cancellationToken);
        }

        var context = new ValidationContext<TRequest>(request);

        var failures = (await Task.WhenAll(
                applicable.Select(v => v.ValidateAsync(context, cancellationToken))))
            .SelectMany(result => result.Errors)
            .Where(failure => failure is not null)
            .ToArray();

        if (failures.Length > 0)
        {
            var errors = failures
                .GroupBy(f => f.PropertyName, StringComparer.Ordinal)
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(f => f.ErrorMessage).Distinct().ToArray(),
                    StringComparer.Ordinal);

            throw new InputValidationException(errors);
        }

        return await next(cancellationToken);
    }
}
