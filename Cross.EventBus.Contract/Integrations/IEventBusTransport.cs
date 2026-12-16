namespace Cross.EventBus.Contract.Integrations;

/// <summary>
/// Broker transport (RabbitMQ / Azure Service Bus / Amazon SQS (SNS+SQS) / Apache Kafka / In-Memory). Registered by provider modules; not used directly by applications.
/// </summary>
public interface IEventBusTransport
{
    Task PublishAsync(IntegrationEvent integrationEvent);

    Task SubscribeAsync<TIntegrationEvent, TIntegrationEventHandler>(string? endpointName = null)
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventHandler<TIntegrationEvent>;

    Task SubscribeBatchAsync<TIntegrationEvent, TIntegrationEventHandler>(
        IntegrationEventBatchOptions options,
        string? endpointName = null)
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventBatchHandler<TIntegrationEvent>;

    Task SubscribeDynamicAsync<TIntegrationEventHandler>(string eventName)
        where TIntegrationEventHandler : IDynamicIntegrationEventHandler;

    Task UnsubscribeDynamicAsync<TIntegrationEventHandler>(string eventName)
        where TIntegrationEventHandler : IDynamicIntegrationEventHandler;

    Task UnsubscribeAsync<TIntegrationEvent, TIntegrationEventHandler>()
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventHandler<TIntegrationEvent>;

    Task UnsubscribeBatchAsync<TIntegrationEvent, TIntegrationEventHandler>()
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventBatchHandler<TIntegrationEvent>;
}
