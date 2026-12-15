namespace Cross.EventBus.Services;

/// <summary>
/// Application facade over <see cref="IEventBusTransport"/> with integration-event enrichers.
/// </summary>
public class EventBusService : IEventBus
{
    private readonly IEventBusTransport _transport;

    [SuppressMessage("ReSharper", "InconsistentNaming")]
    protected ILogger _logger { get; }

    protected readonly IServiceProvider ServiceProvider;

    public EventBusService(IEventBusTransport transport, ILoggerFactory loggerFactory, IServiceProvider serviceProvider)
    {
        _transport = transport ?? throw new ArgumentNullException(nameof(transport));
        if (loggerFactory == null)
        {
            throw new ArgumentNullException(nameof(loggerFactory));
        }

        _logger = loggerFactory.CreateLogger(GetType());
        ServiceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
    }

    public async Task PublishAsync(IntegrationEvent integrationEvent)
    {
        try
        {
            EnrichEvent(integrationEvent);

            await _transport.PublishAsync(integrationEvent).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.IntegrationLogError(integrationEvent, ex, "Error on publishing event {IntegrationEventType} with message: {ExceptionMessage}", integrationEvent.GetType().Name, ex.Message);
            throw;
        }
    }

    public Task SubscribeAsync<TIntegrationEvent, TIntegrationEventHandler>(string? endpointName = null)
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventHandler<TIntegrationEvent>
        => _transport.SubscribeAsync<TIntegrationEvent, TIntegrationEventHandler>(endpointName);

    public Task SubscribeBatchAsync<TIntegrationEvent, TIntegrationEventHandler>(
        IntegrationEventBatchOptions options,
        string? endpointName = null)
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventBatchHandler<TIntegrationEvent>
        => _transport.SubscribeBatchAsync<TIntegrationEvent, TIntegrationEventHandler>(options, endpointName);

    public Task SubscribeDynamicAsync<TIntegrationEventHandler>(string eventName)
        where TIntegrationEventHandler : IDynamicIntegrationEventHandler
        => _transport.SubscribeDynamicAsync<TIntegrationEventHandler>(eventName);

    public Task UnsubscribeDynamicAsync<TIntegrationEventHandler>(string eventName)
        where TIntegrationEventHandler : IDynamicIntegrationEventHandler
        => _transport.UnsubscribeDynamicAsync<TIntegrationEventHandler>(eventName);

    public Task UnsubscribeAsync<TIntegrationEvent, TIntegrationEventHandler>()
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventHandler<TIntegrationEvent>
        => _transport.UnsubscribeAsync<TIntegrationEvent, TIntegrationEventHandler>();

    public Task UnsubscribeBatchAsync<TIntegrationEvent, TIntegrationEventHandler>()
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventBatchHandler<TIntegrationEvent>
        => _transport.UnsubscribeBatchAsync<TIntegrationEvent, TIntegrationEventHandler>();

    protected void EnrichEvent(IntegrationEvent integrationEvent)
    {
        var enrichers = ServiceProvider.GetServices<IIntegrationEventEnricher>();
        foreach (var enricher in enrichers)
        {
            enricher.Enrich(integrationEvent);
        }
    }
}
