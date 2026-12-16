namespace Cross.EventBus.Contract.Tests.Events;

public class TestDynamicIntegrationEventHandler : IDynamicIntegrationEventHandler
{
    public Task Handle(dynamic eventData)
        => Task.CompletedTask;
}
