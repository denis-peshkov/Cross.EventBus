namespace Cross.EventBus.Contract.Integrations;

/// <summary>
/// Handle method is called right before IIntegrationEventHandler.Handle
/// </summary>
public interface IIntegrationEventHandlerBehavior
{
    void Handle(IntegrationEvent integrationEvent);
}
