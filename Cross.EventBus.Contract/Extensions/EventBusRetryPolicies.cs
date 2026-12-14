namespace Cross.EventBus.Contract.Extensions;

public static class EventBusRetryPolicies
{
    public const string EventNameKey = "eventName";

    public const string HandlerTypeNameKey = "handlerTypeName";

    public const string IntegrationEventKey = "integrationEvent";

    public static TimeSpan DefaultSleepDuration(int retryAttempt)
        => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt));

    public static AsyncRetryPolicy CreateProcessRetryPolicy(
        ILogger logger,
        string serviceName,
        int retryCount = 5,
        Func<int, TimeSpan>? sleepDurationProvider = null)
    {
        sleepDurationProvider ??= DefaultSleepDuration;

        return Policy.Handle<Exception>()
            .WaitAndRetryAsync(
                retryCount,
                sleepDurationProvider,
                (ex, time, ctx) =>
                {
                    logger.IntegrationLog(
                        ctx[EventNameKey]?.ToString() ?? string.Empty,
                        serviceName,
                        LogLevel.Warning,
                        ex,
                        "Could not process event {IntegrationEventType} with handler {HandlerTypeName} after {TotalSeconds}s with message: {ExceptionMessage}",
                        ctx[EventNameKey],
                        ctx[HandlerTypeNameKey],
                        time.TotalSeconds,
                        ex.Message);
                });
    }
}
