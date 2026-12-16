namespace Cross.EventBus.Builder;

/// <summary>
/// Immutable snapshot of handler registrations for <see cref="EventBusSubscriptionHostedService"/>.
/// </summary>
public sealed class EventBusHandlerRegistrationCollection
{
    public EventBusHandlerRegistrationCollection(IReadOnlyList<EventBusHandlerRegistration> registrations)
    {
        Registrations = registrations ?? throw new ArgumentNullException(nameof(registrations));
    }

    public IReadOnlyList<EventBusHandlerRegistration> Registrations { get; }
}
