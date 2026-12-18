using System.Diagnostics;
using Mediator;
using Microsoft.Extensions.Logging;

namespace ProductCatalog.Application.Common.Behaviors;

public sealed class LoggingBehavior<TMessage, TResponse>(
    ILogger<LoggingBehavior<TMessage, TResponse>> logger)
    : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
{
    private const long SlowRequestThresholdMs = 500;

    public async ValueTask<TResponse> Handle(
        TMessage message,
        MessageHandlerDelegate<TMessage, TResponse> next,
        CancellationToken cancellationToken)
    {
        var requestName = typeof(TMessage).Name;
        var startTimestamp = Stopwatch.GetTimestamp();

        try
        {
            var response = await next(message, cancellationToken);
            var elapsedMs = (long)Stopwatch.GetElapsedTime(startTimestamp).TotalMilliseconds;

            if (elapsedMs > SlowRequestThresholdMs)
            {
                logger.LogWarning(
                    "Slow request {RequestName} completed in {ElapsedMs} ms",
                    requestName,
                    elapsedMs);
            }
            else
            {
                logger.LogInformation(
                    "Handled {RequestName} in {ElapsedMs} ms",
                    requestName,
                    elapsedMs);
            }

            return response;
        }
        catch (Exception ex)
        {
            var elapsedMs = (long)Stopwatch.GetElapsedTime(startTimestamp).TotalMilliseconds;
            logger.LogError(
                ex,
                "Request {RequestName} failed after {ElapsedMs} ms",
                requestName,
                elapsedMs);
            throw;
        }
    }
}
