namespace Cross.EventBus.Batching;

/// <summary>
/// Accumulates events for <see cref="IIntegrationEventBatchHandler{TIntegrationEvent}"/> subscriptions and flushes by message/time limits.
/// </summary>
public interface IEventBatchDispatcher
{
    /// <summary>
    /// Enqueues <paramref name="integrationEvent"/> for a batch subscription and completes when that event's batch has been handled.
    /// </summary>
    Task EnqueueAsync(
        IntegrationEvent integrationEvent,
        SubscriptionInfo subscription,
        Type eventType,
        IServiceScopeFactory scopeFactory,
        CancellationToken cancellationToken = default);
}
