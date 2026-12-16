namespace Cross.EventBus.Contract.Integrations;

/// <summary>
/// Handles a batch of <typeparamref name="TIntegrationEvent"/> delivered from one endpoint.
/// </summary>
public interface IIntegrationEventBatchHandler<in TIntegrationEvent> : IIntegrationEventHandler
    where TIntegrationEvent : IntegrationEvent
{
    /// <summary>
    /// Processes accumulated events (full <see cref="IntegrationEventBatchOptions.MessageLimit"/> or partial after time limit).
    /// </summary>
    Task Handle(IReadOnlyList<TIntegrationEvent> integrationEvents);
}
