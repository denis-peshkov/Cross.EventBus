namespace Cross.EventBus.Contract.Tests.Events;

public class TestIntegrationEventBatchHandler : IIntegrationEventBatchHandler<TestIntegrationEvent>
{
    public IReadOnlyList<TestIntegrationEvent>? LastBatch { get; private set; }

    public Task Handle(IReadOnlyList<TestIntegrationEvent> integrationEvents)
    {
        LastBatch = integrationEvents.ToList();
        return Task.CompletedTask;
    }
}
