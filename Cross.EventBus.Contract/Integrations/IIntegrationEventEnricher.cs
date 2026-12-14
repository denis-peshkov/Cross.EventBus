namespace Cross.EventBus.Contract.Integrations;

/// <summary>
/// Enrich method is called right before publishing, so event data can be changed if needed, e.g. event metadata 
/// </summary>
public interface IIntegrationEventEnricher
{
    void Enrich(IntegrationEvent integrationEvent);
}
