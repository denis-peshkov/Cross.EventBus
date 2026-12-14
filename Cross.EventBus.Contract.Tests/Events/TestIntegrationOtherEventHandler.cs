namespace Cross.EventBus.Contract.Tests.Events;

public class TestIntegrationOtherEventHandler : IIntegrationEventHandler<TestIntegrationEvent>
{
    public bool Handled { get; private set; }

    public Task Handle(TestIntegrationEvent ev)
        => Task.FromResult(Handled = true);
}
