namespace Cross.EventBus.Contract.Integrations;

/// <summary>
/// Called right before a single-message <c>IIntegrationEventHandler.Handle</c>.
/// Not invoked for batch subscriptions (use <c>event.Metadata</c> there).
/// </summary>
public interface IIntegrationEventHandlerBehavior
{
    void Handle(IntegrationEvent integrationEvent);
}
