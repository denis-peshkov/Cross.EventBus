namespace Cross.EventBus.Providers.RabbitMQ.Tests.Events;

public class TestIntegrationEventHandler : IIntegrationEventHandler<TestIntegrationEvent>
{
    public bool Handled { get; private set; }

    public TestIntegrationEventHandler()
    {
        Handled = false;
    }

    public Task Handle(TestIntegrationEvent ev)
        => Task.FromResult(Handled = true);
}
