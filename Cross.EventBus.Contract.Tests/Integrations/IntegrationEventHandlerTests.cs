namespace Cross.EventBus.Contract.Tests.Integrations;

[TestFixture]
public class IntegrationEventHandlerTests
{
    [Test]
    [Category(TestCategory.UNIT)]
    public async Task Handle_ShouldInvokeHandleAsync_AndLogTrace()
    {
        var logger = new Mock<ILogger<IntegrationEventHandler<TestIntegrationEvent>>>();
        logger.Setup(x => x.IsEnabled(It.IsAny<LogLevel>())).Returns(true);
        var handler = new SpyIntegrationEventHandler(logger.Object);
        var integrationEvent = new TestIntegrationEvent();

        await handler.Handle(integrationEvent);

        handler.HandledEvent.Should().BeSameAs(integrationEvent);
        logger.Verify(
            x => x.Log(
                LogLevel.Trace,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeastOnce);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void EventBusConst_ShouldExposeExpectedKeys()
    {
        EventBusConst.EVENT_BUS_PROVIDER.Should().Be("EventBusProvider");
        EventBusConst.EVENT_BUS_CONNECTION.Should().Be("EventBusConnection");
        EventBusConst.EVENT_BUS_RETRY_COUNT.Should().Be("EventBusRetryCount");
        EventBusConst.EVENT_BUS_USER_NAME.Should().Be("EventBusUserName");
        EventBusConst.EVENT_BUS_PASSWORD.Should().Be("EventBusPassword");
        EventBusConst.SUBSCRIPTION_CLIENT_NAME.Should().Be("SubscriptionClientName");
    }

    private sealed class SpyIntegrationEventHandler : IntegrationEventHandler<TestIntegrationEvent>
    {
        public SpyIntegrationEventHandler(ILogger<IntegrationEventHandler<TestIntegrationEvent>> logger)
            : base(logger)
        {
        }

        public TestIntegrationEvent? HandledEvent { get; private set; }

        protected override Task HandleAsync(TestIntegrationEvent integrationEvent)
        {
            HandledEvent = integrationEvent;
            return Task.CompletedTask;
        }
    }
}
