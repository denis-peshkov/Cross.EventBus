namespace Cross.EventBus.Builder;

/// <summary>
/// Applies <see cref="IEventBusBuilder.AddHandler{TEvent,THandler}"/> subscriptions when the host starts.
/// </summary>
public sealed class EventBusSubscriptionHostedService : IHostedService
{
    private readonly IEventBus _eventBus;

    private readonly EventBusHandlerRegistrationCollection _registrations;

    private readonly ILogger<EventBusSubscriptionHostedService> _logger;

    public EventBusSubscriptionHostedService(
        IEventBus eventBus,
        EventBusHandlerRegistrationCollection registrations,
        ILogger<EventBusSubscriptionHostedService> logger)
    {
        _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
        _registrations = registrations ?? throw new ArgumentNullException(nameof(registrations));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        foreach (var registration in _registrations.Registrations)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _logger.LogDebug(
                "Subscribing {HandlerType} to {EventType}",
                registration.HandlerType.Name,
                registration.EventType.Name);
            await registration.SubscribeAsync(_eventBus).ConfigureAwait(false);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
