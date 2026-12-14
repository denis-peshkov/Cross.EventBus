namespace Cross.EventBus.Contract.Integrations;

public interface IDynamicIntegrationEventHandler
{
    Task Handle(dynamic eventData);
}
