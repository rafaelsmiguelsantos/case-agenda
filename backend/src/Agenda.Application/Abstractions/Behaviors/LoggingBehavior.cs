using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Agenda.Application.Abstractions.Behaviors;

/// <summary>Structured timing and outcome log for every use case execution.</summary>
public sealed class LoggingBehavior<TRequest, TResponse>(
    ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var name = typeof(TRequest).Name;
        var stopwatch = Stopwatch.StartNew();

        logger.LogInformation("Handling {UseCase}", name);

        try
        {
            var response = await next(cancellationToken);
            logger.LogInformation("{UseCase} handled in {Elapsed} ms", name, stopwatch.ElapsedMilliseconds);
            return response;
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                exception,
                "{UseCase} failed after {Elapsed} ms: {Reason}",
                name,
                stopwatch.ElapsedMilliseconds,
                exception.Message);
            throw;
        }
    }
}
