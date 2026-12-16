namespace Cross.EventBus.Contract.Integrations;

public class InMemoryEventBusSubscriptionsManager : IEventBusSubscriptionsManager
{
    private readonly Dictionary<string, List<SubscriptionInfo>> _handlers;

    private readonly List<Type> _eventTypes;

    public event EventHandler<string> OnEventRemoved;

    public InMemoryEventBusSubscriptionsManager()
    {
        _handlers = new Dictionary<string, List<SubscriptionInfo>>();
        _eventTypes = new List<Type>();
    }

    public bool IsEmpty
        => !_handlers.Keys.Any();

    public void Clear()
    {
        _handlers.Clear();
        // Keep type registry in sync so a reused singleton does not resolve stale event types after dispose.
        _eventTypes.Clear();
    }

    public void AddDynamicSubscription<TIntegrationEventHandler>(string eventName)
        where TIntegrationEventHandler : IDynamicIntegrationEventHandler
        => AddHandlerSubscription(SubscriptionInfo.Dynamic(typeof(TIntegrationEventHandler)), eventName, eventType: null);

    public void AddSubscription<TIntegrationEvent, TIntegrationEventHandler>()
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventHandler<TIntegrationEvent>
    {
        var eventName = GetEventKey<TIntegrationEvent>();
        AddHandlerSubscription(SubscriptionInfo.Typed(typeof(TIntegrationEventHandler)), eventName, typeof(TIntegrationEvent));
    }

    public void AddBatchSubscription<TIntegrationEvent, TIntegrationEventHandler>(IntegrationEventBatchOptions options)
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventBatchHandler<TIntegrationEvent>
    {
        var eventName = GetEventKey<TIntegrationEvent>();
        AddHandlerSubscription(SubscriptionInfo.Batch(typeof(TIntegrationEventHandler), options), eventName, typeof(TIntegrationEvent));
    }

    private void AddHandlerSubscription(SubscriptionInfo subscription, string eventName, Type? eventType)
    {
        if (!HasSubscriptionsForEvent(eventName))
        {
            _handlers.Add(eventName, new List<SubscriptionInfo>());
        }

        if (_handlers[eventName].Any(s => s.HandlerType == subscription.HandlerType))
        {
            throw new ArgumentException($"Handler Type {subscription.HandlerType.Name} already registered for '{eventName}'", "handlerType");
        }

        _handlers[eventName].Add(subscription);
        if (eventType != null && !_eventTypes.Contains(eventType))
        {
            _eventTypes.Add(eventType);
        }
    }

    public void RemoveDynamicSubscription<TIntegrationEventHandler>(string eventName)
        where TIntegrationEventHandler : IDynamicIntegrationEventHandler
    {
        var handlerToRemove = FindDynamicSubscriptionToRemove<TIntegrationEventHandler>(eventName);
        DoRemoveHandler(eventName, handlerToRemove);
    }

    public void RemoveSubscription<TIntegrationEvent, TIntegrationEventHandler>()
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventHandler<TIntegrationEvent>
    {
        var handlerToRemove = FindSubscriptionToRemove(eventName: GetEventKey<TIntegrationEvent>(), typeof(TIntegrationEventHandler));
        DoRemoveHandler(GetEventKey<TIntegrationEvent>(), handlerToRemove);
    }

    public void RemoveBatchSubscription<TIntegrationEvent, TIntegrationEventHandler>()
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventBatchHandler<TIntegrationEvent>
    {
        var eventName = GetEventKey<TIntegrationEvent>();
        var handlerToRemove = FindSubscriptionToRemove(eventName, typeof(TIntegrationEventHandler));
        DoRemoveHandler(eventName, handlerToRemove);
    }

    private void DoRemoveHandler(string eventName, SubscriptionInfo subsToRemove)
    {
        if (subsToRemove != null)
        {
            _handlers[eventName].Remove(subsToRemove);
            if (!_handlers[eventName].Any())
            {
                _handlers.Remove(eventName);
                var eventType = _eventTypes.SingleOrDefault(e => e.Name == eventName);
                if (eventType != null)
                {
                    _eventTypes.Remove(eventType);
                }

                RaiseOnEventRemoved(eventName);
            }
        }
    }

    public IEnumerable<SubscriptionInfo> GetHandlersForEvent<TIntegrationEvent>()
        where TIntegrationEvent : IntegrationEvent
    {
        var key = GetEventKey<TIntegrationEvent>();
        return GetHandlersForEvent(key);
    }

    public IEnumerable<SubscriptionInfo> GetHandlersForEvent(string eventName) => _handlers[eventName];

    private void RaiseOnEventRemoved(string eventName)
    {
        var handler = OnEventRemoved;
        handler?.Invoke(this, eventName);
    }

    private SubscriptionInfo FindDynamicSubscriptionToRemove<TIntegrationEventHandler>(string eventName)
        where TIntegrationEventHandler : IDynamicIntegrationEventHandler
        => FindSubscriptionToRemove(eventName, typeof(TIntegrationEventHandler));

    private SubscriptionInfo FindSubscriptionToRemove(string eventName, Type handlerType)
        => !HasSubscriptionsForEvent(eventName) ? null : _handlers[eventName].SingleOrDefault(s => s.HandlerType == handlerType);

    public bool HasSubscriptionsForEvent<TIntegrationEvent>()
        where TIntegrationEvent : IntegrationEvent
    {
        var key = GetEventKey<TIntegrationEvent>();
        return HasSubscriptionsForEvent(key);
    }

    public bool HasSubscriptionsForEvent(string eventName)
        => _handlers.ContainsKey(eventName);

    public Type GetEventTypeByName(string eventName)
        => _eventTypes.SingleOrDefault(t => t.Name == eventName);

    public string GetEventKey<TIntegrationEvent>()
        => typeof(TIntegrationEvent).Name;
}
