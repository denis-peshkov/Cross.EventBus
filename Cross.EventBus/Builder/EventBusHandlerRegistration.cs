namespace Cross.EventBus.Builder;

/// <summary>
/// Descriptor for a typed handler subscription created via <see cref="IEventBusBuilder.AddHandler{TEvent,THandler}"/>.
/// </summary>
public sealed class EventBusHandlerRegistration
{
    public EventBusHandlerRegistration(
        Type eventType,
        Type handlerType,
        Func<IEventBus, Task> subscribeAsync)
    {
        EventType = eventType ?? throw new ArgumentNullException(nameof(eventType));
        HandlerType = handlerType ?? throw new ArgumentNullException(nameof(handlerType));
        SubscribeAsync = subscribeAsync ?? throw new ArgumentNullException(nameof(subscribeAsync));
    }

    public Type EventType { get; }

    public Type HandlerType { get; }

    public Func<IEventBus, Task> SubscribeAsync { get; }
}
