namespace Cross.EventBus.Builder;

/// <summary>
/// Fluent registration for EventBus handlers and transport modules.
/// </summary>
public interface IEventBusBuilder
{
    IServiceCollection Services { get; }

    IConfiguration Configuration { get; }

    /// <summary>
    /// Registers <typeparamref name="THandler"/> in DI and schedules <c>SubscribeAsync</c> on host start.
    /// </summary>
    /// <param name="endpointName">
    /// Optional RabbitMQ queue / Azure Service Bus subscription name; omit to keep the provider default / formatter.
    /// Explicit names take priority over <see cref="SetEndpointNameFormatter"/>.
    /// </param>
    IEventBusBuilder AddHandler<TEvent, THandler>(string? endpointName = null)
        where TEvent : IntegrationEvent
        where THandler : class, IIntegrationEventHandler<TEvent>;

    /// <summary>
    /// Registers a batch handler: accumulate up to <see cref="IntegrationEventBatchOptions.MessageLimit"/>
    /// or <see cref="IntegrationEventBatchOptions.TimeLimit"/>, then call <c>Handle(IReadOnlyList{TEvent})</c>.
    /// </summary>
    /// <param name="configure">Optional batch limits / group-by.</param>
    /// <param name="endpointName">Optional queue / subscription name (same as <see cref="AddHandler{TEvent,THandler}"/>).</param>
    IEventBusBuilder AddBatchHandler<TEvent, THandler>(
        Action<IntegrationEventBatchOptions>? configure = null,
        string? endpointName = null)
        where TEvent : IntegrationEvent
        where THandler : class, IIntegrationEventBatchHandler<TEvent>;

    /// <summary>
    /// Same as <see cref="AddBatchHandler{TEvent,THandler}(Action{IntegrationEventBatchOptions}?, string?)"/> with a typed group key.
    /// </summary>
    IEventBusBuilder AddBatchHandler<TEvent, THandler>(
        Action<IntegrationEventBatchOptions> configure,
        Func<TEvent, string> groupBy,
        string? endpointName = null)
        where TEvent : IntegrationEvent
        where THandler : class, IIntegrationEventBatchHandler<TEvent>;

    /// <summary>
    /// Sets the endpoint name formatter used when <see cref="AddHandler{TEvent,THandler}"/> has no explicit name.
    /// Default is <c>{EventName}.{SubscriptionClientName}</c>.
    /// </summary>
    IEventBusBuilder SetEndpointNameFormatter(IEndpointNameFormatter formatter);
}
