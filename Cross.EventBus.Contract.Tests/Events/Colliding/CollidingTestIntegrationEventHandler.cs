namespace Cross.EventBus.Contract.Tests.Events.Colliding;

public class CollidingTestIntegrationEventHandler : IIntegrationEventHandler<TestIntegrationEvent>
{
    public Task Handle(TestIntegrationEvent @event)
        => Task.CompletedTask;
}
