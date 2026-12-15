namespace Cross.EventBus.Contract.Integrations;

/// <summary>
/// Broker transport (RabbitMQ / Azure Service Bus / In-Memory). Registered by provider modules; not used directly by applications.
/// </summary>
public interface IEventBusTransport
{
    Task PublishAsync(IntegrationEvent integrationEvent);

    Task SubscribeAsync<TIntegrationEvent, TIntegrationEventHandler>(string? endpointName = null)
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventHandler<TIntegrationEvent>;

    Task SubscribeDynamicAsync<TIntegrationEventHandler>(string eventName)
        where TIntegrationEventHandler : IDynamicIntegrationEventHandler;

    Task UnsubscribeDynamicAsync<TIntegrationEventHandler>(string eventName)
        where TIntegrationEventHandler : IDynamicIntegrationEventHandler;

    Task UnsubscribeAsync<TIntegrationEvent, TIntegrationEventHandler>()
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventHandler<TIntegrationEvent>;
}
