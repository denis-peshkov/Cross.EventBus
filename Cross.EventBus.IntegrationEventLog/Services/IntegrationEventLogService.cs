namespace Cross.EventBus.IntegrationEventLog.Services;

public class IntegrationEventLogService : IIntegrationEventLogService, IAsyncDisposable
{
    private readonly IntegrationEventLogContext _integrationEventLogContext;

    private volatile bool _disposed;

    public IntegrationEventLogService(DbConnection dbConnection)
    {
        if (dbConnection == null)
        {
            throw new ArgumentNullException(nameof(dbConnection));
        }

        _integrationEventLogContext = new IntegrationEventLogContext(
            new DbContextOptionsBuilder<IntegrationEventLogContext>()
                .UseSqlServer(dbConnection)
                .Options);
    }

    public async Task<IEnumerable<IntegrationEventLogEntryEntity>> RetrieveEventLogsPendingToPublish(Guid transactionId)
    {
        var tid = transactionId.ToString();
        var result = await _integrationEventLogContext
            .IntegrationEventLog
            .Where(e => e.TransactionId == tid && e.State == EventStateEnum.NotPublished)
            .ToListAsync()
            .ConfigureAwait(false);
        if (result.Any())
        {
            return result
                .OrderBy(o => o.CreatedAt)
                .Select(e =>
                {
                    var eventType = IntegrationEventTypeResolver.Resolve(e.EventTypeName, e.EventTypeShortName);
                    if (eventType == null)
                    {
                        throw new InvalidOperationException(
                            $"Cannot resolve integration event type '{e.EventTypeName}' for outbox entry {e.Id}.");
                    }

                    return e.DeserializeJsonContent(eventType);
                });
        }

        return Enumerable.Empty<IntegrationEventLogEntryEntity>();
    }

    public Task SaveEvent(IntegrationEvent ev, IDbContextTransaction transaction)
    {
        if (transaction == null)
        {
            throw new ArgumentNullException(nameof(transaction));
        }

        var eventLogEntry = new IntegrationEventLogEntryEntity(ev, transaction.TransactionId);
        _integrationEventLogContext.Database.UseTransaction(transaction.GetDbTransaction());
        _integrationEventLogContext.IntegrationEventLog.Add(eventLogEntry);
        return _integrationEventLogContext.SaveChangesAsync();
    }

    public Task MarkEventAsPublished(Guid eventId)
        => UpdateEventStatus(eventId, EventStateEnum.Published);

    public Task MarkEventAsInProgress(Guid eventId)
        => UpdateEventStatus(eventId, EventStateEnum.InProgress);

    public Task MarkEventAsFailed(Guid eventId)
        => UpdateEventStatus(eventId, EventStateEnum.PublishingFailed);

    private Task UpdateEventStatus(Guid eventId, EventStateEnum status)
    {
        var eventLogEntry = _integrationEventLogContext.IntegrationEventLog.Single(ie => ie.Id == eventId);
        eventLogEntry.State = status;
        if (status == EventStateEnum.InProgress)
        {
            eventLogEntry.TimesSent++;
        }

        _integrationEventLogContext.IntegrationEventLog.Update(eventLogEntry);
        return _integrationEventLogContext.SaveChangesAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await DisposeAsyncCore().ConfigureAwait(false);
        GC.SuppressFinalize(this);
    }

    protected virtual async ValueTask DisposeAsyncCore()
    {
        if (_disposed)
        {
            return;
        }

        if (_integrationEventLogContext != null)
        {
            await _integrationEventLogContext.DisposeAsync().ConfigureAwait(false);
        }

        _disposed = true;
    }
}
