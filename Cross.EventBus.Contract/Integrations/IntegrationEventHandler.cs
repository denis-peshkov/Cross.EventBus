namespace Cross.EventBus.Contract.Integrations;

public abstract class IntegrationEventHandler<TIntegrationEvent> : IIntegrationEventHandler<TIntegrationEvent>
    where TIntegrationEvent : IntegrationEvent
{
    [SuppressMessage("ReSharper", "InconsistentNaming")]
    protected ILogger<IntegrationEventHandler<TIntegrationEvent>> _logger { get; }

    protected IntegrationEventHandler(ILogger<IntegrationEventHandler<TIntegrationEvent>> logger)
    {
        _logger = logger;
    }

    public async Task Handle(TIntegrationEvent integrationEvent)
    {
        _logger.IntegrationLogTrace(integrationEvent, "Обработка интеграционного события {IntegrationEventType} началась", integrationEvent.GetType().Name);

        var sw = new Stopwatch();
        sw.Start();
        await HandleAsync(integrationEvent).ConfigureAwait(false);
        sw.Stop();

        _logger.IntegrationLogTrace(integrationEvent, "Обработка интеграционного события {IntegrationEventType} завершилась успешно за {ElapsedMilliseconds} ms.", integrationEvent.GetType().Name, sw.ElapsedMilliseconds);
    }

    protected abstract Task HandleAsync(TIntegrationEvent integrationEvent);
}
