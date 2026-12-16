namespace Cross.EventBus.Contract.Integrations;

public class InMemoryEventBusSubscriptionsManager : IEventBusSubscriptionsManager
{
    private readonly Dictionary<string, List<SubscriptionInfo>> _handlers = new();

    private readonly List<Type> _eventTypes = new();

    // Serializes registry mutate/read; not reentrant — raise OnEventRemoved outside the lock.
    private readonly SemaphoreSlim _sync = new SemaphoreSlim(1, 1);

    public event EventHandler<string> OnEventRemoved;

    public bool IsEmpty
        => WithLock(() => _handlers.Count == 0);

    public void Clear()
    {
        WithLock(() =>
        {
            _handlers.Clear();
            // Keep type registry in sync so a reused singleton does not resolve stale event types after dispose.
            _eventTypes.Clear();
        });
    }

    public void AddDynamicSubscription<TIntegrationEventHandler>(string eventName)
        where TIntegrationEventHandler : IDynamicIntegrationEventHandler
        => WithLock(() => AddHandlerSubscription(SubscriptionInfo.Dynamic(typeof(TIntegrationEventHandler)), eventName, eventType: null));

    public void AddSubscription<TIntegrationEvent, TIntegrationEventHandler>()
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventHandler<TIntegrationEvent>
    {
        var eventName = GetEventKey<TIntegrationEvent>();
        WithLock(() => AddHandlerSubscription(SubscriptionInfo.Typed(typeof(TIntegrationEventHandler)), eventName, typeof(TIntegrationEvent)));
    }

    public void AddBatchSubscription<TIntegrationEvent, TIntegrationEventHandler>(IntegrationEventBatchOptions options)
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventBatchHandler<TIntegrationEvent>
    {
        var eventName = GetEventKey<TIntegrationEvent>();
        WithLock(() => AddHandlerSubscription(SubscriptionInfo.Batch(typeof(TIntegrationEventHandler), options), eventName, typeof(TIntegrationEvent)));
    }

    private void AddHandlerSubscription(SubscriptionInfo subscription, string eventName, Type? eventType)
    {
        if (!_handlers.TryGetValue(eventName, out var handlers))
        {
            handlers = new List<SubscriptionInfo>();
            _handlers.Add(eventName, handlers);
        }

        if (handlers.Any(s => s.HandlerType == subscription.HandlerType))
        {
            throw new ArgumentException($"Handler Type {subscription.HandlerType.Name} already registered for '{eventName}'", "handlerType");
        }

        handlers.Add(subscription);
        if (eventType == null)
        {
            return;
        }

        // Event key is CLR type.Name (broker exchange/topic/Subject). Reject a second type with the same short name.
        var conflict = _eventTypes.FirstOrDefault(t => t != eventType && t.Name == eventType.Name);
        if (conflict != null)
        {
            throw new ArgumentException(
                $"Event key '{eventType.Name}' is already used by '{conflict.FullName}'. " +
                "Rename one of the types; GetEventKey uses the CLR type name without namespace.",
                nameof(eventType));
        }

        if (!_eventTypes.Contains(eventType))
        {
            _eventTypes.Add(eventType);
        }
    }

    public void RemoveDynamicSubscription<TIntegrationEventHandler>(string eventName)
        where TIntegrationEventHandler : IDynamicIntegrationEventHandler
    {
        string? removedEventName = null;
        WithLock(() =>
        {
            var handlerToRemove = FindSubscriptionToRemove(eventName, typeof(TIntegrationEventHandler));
            removedEventName = DoRemoveHandler(eventName, handlerToRemove);
        });
        RaiseOnEventRemoved(removedEventName);
    }

    public void RemoveSubscription<TIntegrationEvent, TIntegrationEventHandler>()
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventHandler<TIntegrationEvent>
    {
        var eventName = GetEventKey<TIntegrationEvent>();
        string? removedEventName = null;
        WithLock(() =>
        {
            var handlerToRemove = FindSubscriptionToRemove(eventName, typeof(TIntegrationEventHandler));
            removedEventName = DoRemoveHandler(eventName, handlerToRemove);
        });
        RaiseOnEventRemoved(removedEventName);
    }

    public void RemoveBatchSubscription<TIntegrationEvent, TIntegrationEventHandler>()
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventBatchHandler<TIntegrationEvent>
    {
        var eventName = GetEventKey<TIntegrationEvent>();
        string? removedEventName = null;
        WithLock(() =>
        {
            var handlerToRemove = FindSubscriptionToRemove(eventName, typeof(TIntegrationEventHandler));
            removedEventName = DoRemoveHandler(eventName, handlerToRemove);
        });
        RaiseOnEventRemoved(removedEventName);
    }

    /// <returns>Event name when the last handler for that event was removed; otherwise null.</returns>
    private string? DoRemoveHandler(string eventName, SubscriptionInfo? subsToRemove)
    {
        if (subsToRemove == null || !_handlers.TryGetValue(eventName, out var handlers))
        {
            return null;
        }

        handlers.Remove(subsToRemove);
        if (handlers.Count != 0)
        {
            return null;
        }

        _handlers.Remove(eventName);
        var eventType = _eventTypes.SingleOrDefault(e => e.Name == eventName);
        if (eventType != null)
        {
            _eventTypes.Remove(eventType);
        }

        return eventName;
    }

    public IEnumerable<SubscriptionInfo> GetHandlersForEvent<TIntegrationEvent>()
        where TIntegrationEvent : IntegrationEvent
        => GetHandlersForEvent(GetEventKey<TIntegrationEvent>());

    public IEnumerable<SubscriptionInfo> GetHandlersForEvent(string eventName)
        => WithLock(() =>
            _handlers.TryGetValue(eventName, out var list)
                ? list.ToArray()
                : Array.Empty<SubscriptionInfo>());

    private void RaiseOnEventRemoved(string? eventName)
    {
        if (eventName == null)
        {
            return;
        }

        OnEventRemoved?.Invoke(this, eventName);
    }

    private SubscriptionInfo? FindSubscriptionToRemove(string eventName, Type handlerType)
        => !_handlers.TryGetValue(eventName, out var handlers)
            ? null
            : handlers.SingleOrDefault(s => s.HandlerType == handlerType);

    public bool HasSubscriptionsForEvent<TIntegrationEvent>()
        where TIntegrationEvent : IntegrationEvent
        => HasSubscriptionsForEvent(GetEventKey<TIntegrationEvent>());

    public bool HasSubscriptionsForEvent(string eventName)
        => WithLock(() => _handlers.ContainsKey(eventName));

    public Type GetEventTypeByName(string eventName)
        => WithLock(() => _eventTypes.SingleOrDefault(t => t.Name == eventName));

    /// <summary>
    /// Broker / registry key for the event: CLR <see cref="Type.Name"/> (no namespace).
    /// Duplicate short names across namespaces are rejected when the second type is subscribed.
    /// </summary>
    public string GetEventKey<TIntegrationEvent>()
        => typeof(TIntegrationEvent).Name;

    private void WithLock(Action action)
    {
        _sync.Wait();
        try
        {
            action();
        }
        finally
        {
            _sync.Release();
        }
    }

    private T WithLock<T>(Func<T> func)
    {
        _sync.Wait();
        try
        {
            return func();
        }
        finally
        {
            _sync.Release();
        }
    }
}
