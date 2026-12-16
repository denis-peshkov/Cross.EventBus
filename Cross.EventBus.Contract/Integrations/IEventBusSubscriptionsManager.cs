namespace Cross.EventBus.Contract.Integrations;

public interface IEventBusSubscriptionsManager
{
    bool IsEmpty { get; }

    event EventHandler<string> OnEventRemoved;

    void AddSubscription<TIntegrationEvent, TIntegrationEventHandler>()
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventHandler<TIntegrationEvent>;

    void AddBatchSubscription<TIntegrationEvent, TIntegrationEventHandler>(IntegrationEventBatchOptions options)
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventBatchHandler<TIntegrationEvent>;

    void RemoveSubscription<TIntegrationEvent, TIntegrationEventHandler>()
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventHandler<TIntegrationEvent>;

    void RemoveBatchSubscription<TIntegrationEvent, TIntegrationEventHandler>()
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventBatchHandler<TIntegrationEvent>;

    void AddDynamicSubscription<TIntegrationEventHandler>(string eventName)
        where TIntegrationEventHandler : IDynamicIntegrationEventHandler;

    void RemoveDynamicSubscription<TIntegrationEventHandler>(string eventName)
        where TIntegrationEventHandler : IDynamicIntegrationEventHandler;

    bool HasSubscriptionsForEvent<TIntegrationEvent>()
        where TIntegrationEvent : IntegrationEvent;

    bool HasSubscriptionsForEvent(string eventName);

    Type GetEventTypeByName(string eventName);

    void Clear();

    IEnumerable<SubscriptionInfo> GetHandlersForEvent<TIntegrationEvent>()
        where TIntegrationEvent : IntegrationEvent;

    IEnumerable<SubscriptionInfo> GetHandlersForEvent(string eventName);

    string GetEventKey<TIntegrationEvent>();
}
