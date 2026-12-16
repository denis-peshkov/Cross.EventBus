namespace Cross.EventBus.IntegrationEventLog.Services;

public class EventBusWithIntegrationEventLogService<TDatabaseContext> : EventBusService, IEventBusWithIntegrationEventLogService, IAsyncDisposable
    where TDatabaseContext : DbContext
{
    private readonly TDatabaseContext _context;

    private readonly IIntegrationEventLogService _eventLogService;

    private volatile bool _disposedValue;

    public EventBusWithIntegrationEventLogService(
        IEventBusTransport transport,
        TDatabaseContext context,
        Func<DbConnection, IIntegrationEventLogService> integrationEventLogServiceFactory,
        ILoggerFactory loggerFactory,
        IServiceProvider serviceProvider)
        : base(transport, loggerFactory, serviceProvider)
    {
        _context = context;
        _eventLogService = integrationEventLogServiceFactory(_context.Database.GetDbConnection());
    }

    public async Task PublishEventThroughEventBusAndSave(IntegrationEvent integrationEvent, string appName)
    {
        await SaveEventAndContextChangesAsync(integrationEvent).ConfigureAwait(false);
        await PublishEventThroughEventBusAsync(integrationEvent, appName).ConfigureAwait(false);
    }

    public async Task PublishEventsThroughEventBus(Guid transactionId, string appName)
    {
        var pendingIntegrationEventsLogEntriesEntities = await _eventLogService.RetrieveEventLogsPendingToPublish(transactionId).ConfigureAwait(false);
        foreach (var integrationEventLogEntryEntity in pendingIntegrationEventsLogEntriesEntities)
        {
            await PublishEventThroughEventBusAsync(integrationEventLogEntryEntity.IntegrationEvent, appName).ConfigureAwait(false);
        }
    }

    public async Task SaveEvent(IntegrationEvent integrationEvent)
    {
        _logger.LogInformation("----- Постановка в очередь интеграционного события {IntegrationEventId} в хранилище (репозиторий) ({@IntegrationEvent})", integrationEvent.Id, integrationEvent);
        await _eventLogService.SaveEvent(integrationEvent, _context.Database.CurrentTransaction).ConfigureAwait(false);
    }

    private async Task PublishEventThroughEventBusAsync(IntegrationEvent integrationEvent, string appName)
    {
        EnrichEvent(integrationEvent);

        try
        {
            await _eventLogService.MarkEventAsInProgress(integrationEvent.Id).ConfigureAwait(false);
            await PublishAsync(integrationEvent).ConfigureAwait(false);
            await _eventLogService.MarkEventAsPublished(integrationEvent.Id).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ОШИБКА публикации интеграционного события: {IntegrationEventId} из {AppName}", integrationEvent.Id, appName);
            await _eventLogService.MarkEventAsFailed(integrationEvent.Id).ConfigureAwait(false);
        }
    }

    private async Task SaveEventAndContextChangesAsync(IntegrationEvent integrationEvent)
    {
        _logger.LogInformation("----- Постановка в очередь интеграционного события {IntegrationEventId} в хранилище (репозиторий) ({@IntegrationEvent})", integrationEvent.Id, integrationEvent);

        // Использование стратегии устойчивости EF Core при использовании нескольких DbContexts в явном методе BeginTransaction().
        // См.: https://docs.microsoft.com/en-us/ef/core/miscellaneous/connection-resiliency.
        await ResilientTransaction.New(_context)
            .ExecuteAsync(async () =>
            {
                // Достижение атомарности между операцией исходной базы данных и IntegrationEventLog благодаря локальной транзакции.
                await _context.SaveChangesAsync().ConfigureAwait(false);
                await _eventLogService.SaveEvent(integrationEvent, _context.Database.CurrentTransaction).ConfigureAwait(false);
            })
            .ConfigureAwait(false);
    }

    public async ValueTask DisposeAsync()
    {
        await DisposeAsyncCore().ConfigureAwait(false);
        GC.SuppressFinalize(this);
    }

    protected virtual async ValueTask DisposeAsyncCore()
    {
        if (_disposedValue)
        {
            return;
        }

        if (_eventLogService is IAsyncDisposable asyncDisposable)
        {
            await asyncDisposable.DisposeAsync().ConfigureAwait(false);
        }

        _disposedValue = true;
    }
}
