namespace Cross.EventBus.IntegrationEventLog.Services;

public interface IIntegrationEventLogService
{
    Task<IEnumerable<IntegrationEventLogEntryEntity>> RetrieveEventLogsPendingToPublish(Guid transactionId);

    Task SaveEvent(IntegrationEvent ev, IDbContextTransaction transaction);

    Task MarkEventAsPublished(Guid eventId);

    Task MarkEventAsInProgress(Guid eventId);

    Task MarkEventAsFailed(Guid eventId);
}
