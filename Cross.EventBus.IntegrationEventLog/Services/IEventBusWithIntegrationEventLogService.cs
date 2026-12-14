namespace Cross.EventBus.IntegrationEventLog.Services;

public interface IEventBusWithIntegrationEventLogService
{
    Task PublishEventThroughEventBusAndSave(IntegrationEvent integrationEvent, string appName);

    Task PublishEventsThroughEventBus(Guid transactionId, string appName);

    Task SaveEvent(IntegrationEvent integrationEvent);
}
