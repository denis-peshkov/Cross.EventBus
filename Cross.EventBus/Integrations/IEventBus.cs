namespace Cross.EventBus.Integrations;

/// <summary>
/// Application-facing event bus API. Implemented by <c>EventBusService</c> (enrichers + transport).
/// Prefer this over <c>IEventBusTransport</c>; providers register the transport only.
/// </summary>
public interface IEventBus
{
    /// <summary>
    /// Publishes an integration event after running registered enrichers, then sends it through the transport.
    /// </summary>
    /// <param name="integrationEvent">Event payload to publish. Must not be <see langword="null"/>.</param>
    Task PublishAsync(IntegrationEvent integrationEvent);

    /// <summary>
    /// Subscribes a typed handler to <typeparamref name="TIntegrationEvent"/>.
    /// With <c>AddCrossEventBus</c> / <c>AddHandler</c>, the host usually calls this on start; call manually only for advanced scenarios.
    /// </summary>
    /// <typeparam name="TIntegrationEvent">Integration event type to listen for.</typeparam>
    /// <typeparam name="TIntegrationEventHandler">Handler that processes <typeparamref name="TIntegrationEvent"/>.</typeparam>
    /// <param name="endpointName">
    /// Optional broker endpoint override (RabbitMQ queue / Azure Service Bus subscription).
    /// When <see langword="null"/> or whitespace, the provider default naming is used.
    /// </param>
    Task SubscribeAsync<TIntegrationEvent, TIntegrationEventHandler>(string? endpointName = null)
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventHandler<TIntegrationEvent>;

    /// <summary>
    /// Subscribes a batch handler that receives accumulated <typeparamref name="TIntegrationEvent"/> lists.
    /// </summary>
    Task SubscribeBatchAsync<TIntegrationEvent, TIntegrationEventHandler>(
        IntegrationEventBatchOptions options,
        string? endpointName = null)
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventBatchHandler<TIntegrationEvent>;

    /// <summary>
    /// Subscribes a dynamic handler to events identified by <paramref name="eventName"/> (routing key / subject),
    /// when the concrete CLR event type is not known at compile time.
    /// </summary>
    /// <typeparam name="TIntegrationEventHandler">Handler that receives the raw event payload.</typeparam>
    /// <param name="eventName">Broker event name (typically the integration event type name used by the transport).</param>
    Task SubscribeDynamicAsync<TIntegrationEventHandler>(string eventName)
        where TIntegrationEventHandler : IDynamicIntegrationEventHandler;

    /// <summary>
    /// Removes a previously registered dynamic subscription for <paramref name="eventName"/>.
    /// </summary>
    /// <typeparam name="TIntegrationEventHandler">Dynamic handler type that was subscribed.</typeparam>
    /// <param name="eventName">Broker event name used when subscribing.</param>
    Task UnsubscribeDynamicAsync<TIntegrationEventHandler>(string eventName)
        where TIntegrationEventHandler : IDynamicIntegrationEventHandler;

    /// <summary>
    /// Removes a typed subscription for <typeparamref name="TIntegrationEvent"/> and <typeparamref name="TIntegrationEventHandler"/>.
    /// Stops consuming that handler binding; broker topology cleanup depends on the provider.
    /// </summary>
    /// <typeparam name="TIntegrationEvent">Integration event type that was subscribed.</typeparam>
    /// <typeparam name="TIntegrationEventHandler">Handler type that was subscribed.</typeparam>
    Task UnsubscribeAsync<TIntegrationEvent, TIntegrationEventHandler>()
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventHandler<TIntegrationEvent>;

    /// <summary>
    /// Removes a batch subscription for <typeparamref name="TIntegrationEvent"/> / <typeparamref name="TIntegrationEventHandler"/>.
    /// </summary>
    Task UnsubscribeBatchAsync<TIntegrationEvent, TIntegrationEventHandler>()
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventBatchHandler<TIntegrationEvent>;
}
