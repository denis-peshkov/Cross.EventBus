namespace Cross.EventBus.Contract.Extensions;

public static class IntegrationLogExtensions
{
    private static int MaxSizeInBytes => 200 * 1024;

    /// <summary>Sentinel when payload size cannot be computed; full event body is omitted from the log context.</summary>
    private static int UnknownSize => -1;

    public static void IntegrationLogTrace(this ILogger logger, IntegrationEvent ev, [StringSyntax("CompositeFormat"), NotNull] string? message, params object?[] args)
    {
        logger.IntegrationLog(ev, LogLevel.Trace, null, message, args);
    }

    public static void IntegrationLogTrace(this ILogger logger, IntegrationEvent ev, Exception? ex, [StringSyntax("CompositeFormat"), NotNull] string? message, params object?[] args)
    {
        logger.IntegrationLog(ev, LogLevel.Trace, ex, message, args);
    }

    public static void IntegrationLogDebug(this ILogger logger, IntegrationEvent ev, [StringSyntax("CompositeFormat"), NotNull] string? message, params object?[] args)
    {
        logger.IntegrationLog(ev, LogLevel.Debug, null, message, args);
    }

    public static void IntegrationLogDebug(this ILogger logger, IntegrationEvent ev, Exception? ex, [StringSyntax("CompositeFormat"), NotNull] string? message, params object?[] args)
    {
        logger.IntegrationLog(ev, LogLevel.Debug, ex, message, args);
    }

    public static void IntegrationLogInformation(this ILogger logger, IntegrationEvent ev, [StringSyntax("CompositeFormat"), NotNull] string? message, params object?[] args)
    {
        logger.IntegrationLog(ev, LogLevel.Information, null, message, args);
    }

    public static void IntegrationLogInformation(this ILogger logger, IntegrationEvent ev, Exception? ex, [StringSyntax("CompositeFormat"), NotNull] string? message, params object?[] args)
    {
        logger.IntegrationLog(ev, LogLevel.Information, ex, message, args);
    }

    public static void IntegrationLogWarning(this ILogger logger, IntegrationEvent ev, [StringSyntax("CompositeFormat"), NotNull] string? message, params object?[] args)
    {
        logger.IntegrationLog(ev, LogLevel.Warning, null, message, args);
    }

    public static void IntegrationLogWarning(this ILogger logger, IntegrationEvent ev, Exception? ex, [StringSyntax("CompositeFormat"), NotNull] string? message, params object?[] args)
    {
        logger.IntegrationLog(ev, LogLevel.Warning, ex, message, args);
    }

    public static void IntegrationLogError(this ILogger logger, IntegrationEvent ev, [StringSyntax("CompositeFormat"), NotNull] string? message, params object?[] args)
    {
        logger.IntegrationLog(ev, LogLevel.Error, null, message, args);
    }

    public static void IntegrationLogError(this ILogger logger, IntegrationEvent ev, Exception? ex, [StringSyntax("CompositeFormat"), NotNull] string? message, params object?[] args)
    {
        logger.IntegrationLog(ev, LogLevel.Error, ex, message, args);
    }

    public static void IntegrationLogCritical(this ILogger logger, IntegrationEvent ev, [StringSyntax("CompositeFormat"), NotNull] string? message, params object?[] args)
    {
        logger.IntegrationLog(ev, LogLevel.Critical, null, message, args);
    }

    public static void IntegrationLogCritical(this ILogger logger, IntegrationEvent ev, Exception? ex, [StringSyntax("CompositeFormat"), NotNull] string? message, params object?[] args)
    {
        logger.IntegrationLog(ev, LogLevel.Critical, ex, message, args);
    }

    [SuppressMessage("ReSharper", "UnusedMember.Local")]
    private static void IntegrationLog(this ILogger logger, IntegrationEvent ev, LogLevel logLevel, [StringSyntax("CompositeFormat"), NotNull] string? message, params object?[] args)
    {
        logger.IntegrationLog(ev, logLevel, null, message, args);
    }

    private static void IntegrationLog(this ILogger logger, IntegrationEvent ev, LogLevel logLevel, Exception? ex, [StringSyntax("CompositeFormat"), NotNull] string? message, params object?[] args)
    {
        if (!logger.IsEnabled(logLevel))
        {
            return;
        }

        var size = GetObjectSize(ev);

        using var _0 = LogContext.PushProperty("IntegrationEventSize", size);
        using var _1 = LogContext.PushProperty("IntegrationEvent", ShouldOmitEventBody(size) ? null : ev);
        using var _2 = LogContext.PushProperty("IntegrationEventType", ev.GetType().Name);
        using var _3 = LogContext.PushProperty("IntegrationEventId", ev.Id);

        // ReSharper disable once TemplateIsNotCompileTimeConstantProblem
        logger.Log(logLevel, ex, message, args);
    }

    private static bool ShouldOmitEventBody(int size)
        => size < 0 || size > MaxSizeInBytes;

    private static int GetObjectSize(object obj)
    {
        try
        {
            var jsonString = JsonSerializer.Serialize(obj);
            return Encoding.UTF8.GetByteCount(jsonString);
        }
        catch (Exception)
        {
            // Do not let logging helpers replace the caller's exception / swallow the original log line.
            return UnknownSize;
        }
    }

    public static void IntegrationLog(this ILogger logger, string eventName, string serviceName, LogLevel logLevel, [StringSyntax("CompositeFormat"), NotNull] string? message, params object?[] args)
    {
        logger.IntegrationLog(eventName, serviceName, logLevel, null, message, args);
    }

    public static void IntegrationLog(this ILogger logger, string eventName, string serviceName, LogLevel logLevel, Exception? ex, [StringSyntax("CompositeFormat"), NotNull] string? message, params object?[] args)
    {
        if (!logger.IsEnabled(logLevel))
        {
            return;
        }

        using var _1 = LogContext.PushProperty("IntegrationEventType", eventName);
        using var _3 = LogContext.PushProperty("IntegrationEventQueue", eventName + "." + serviceName);

        // ReSharper disable once TemplateIsNotCompileTimeConstantProblem
        logger.Log(logLevel, ex, message, args);
    }
}
