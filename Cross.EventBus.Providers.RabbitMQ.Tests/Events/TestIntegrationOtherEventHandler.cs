namespace Cross.EventBus.Providers.RabbitMQ.Tests.Events;

public class TestIntegrationOtherEventHandler : IIntegrationEventHandler<TestIntegrationEvent>
{
    public bool Handled { get; private set; }

    public TestIntegrationOtherEventHandler()
    {
        Handled = false;
    }

    public Task Handle(TestIntegrationEvent ev)
        => Task.FromResult(Handled = true);
}
