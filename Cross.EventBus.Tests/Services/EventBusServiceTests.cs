namespace Cross.EventBus.Tests.Services;

[TestFixture]
public class EventBusServiceTests
{
    private Mock<IEventBusTransport> _transportMock = null!;
    private ServiceProvider _serviceProvider = null!;
    private EventBusService _eventBusService = null!;

    [SetUp]
    public void SetUp()
    {
        _transportMock = new Mock<IEventBusTransport>();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IIntegrationEventEnricher>(new TestIntegrationEventEnricher());
        _serviceProvider = services.BuildServiceProvider();

        _eventBusService = new EventBusService(
            _transportMock.Object,
            _serviceProvider.GetRequiredService<ILoggerFactory>(),
            _serviceProvider);
    }

    [TearDown]
    public async Task TearDown()
    {
        await _serviceProvider.DisposeAsync();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task PublishAsync_ShouldEnrichAndPublishEvent()
    {
        var integrationEvent = new TestQueueIntegrationEvent();

        await _eventBusService.PublishAsync(integrationEvent);

        integrationEvent.Metadata.Should().ContainKey("enriched");
        _transportMock.Verify(x => x.PublishAsync(integrationEvent), Times.Once);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task PublishAsync_ShouldRethrow_WhenTransportFails()
    {
        var integrationEvent = new TestQueueIntegrationEvent();
        _transportMock
            .Setup(x => x.PublishAsync(It.IsAny<IntegrationEvent>()))
            .ThrowsAsync(new InvalidOperationException("publish failed"));

        Func<Task> act = () => _eventBusService.PublishAsync(integrationEvent);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("publish failed");
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task SubscribeAsync_ShouldDelegateToTransport()
    {
        await _eventBusService.SubscribeAsync<TestQueueIntegrationEvent, TestQueueIntegrationEventHandler>();

        _transportMock.Verify(
            x => x.SubscribeAsync<TestQueueIntegrationEvent, TestQueueIntegrationEventHandler>(null),
            Times.Once);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task SubscribeAsync_ShouldPassEndpointNameToTransport()
    {
        const string endpointName = "ordering.order-started";

        await _eventBusService.SubscribeAsync<TestQueueIntegrationEvent, TestQueueIntegrationEventHandler>(endpointName);

        _transportMock.Verify(
            x => x.SubscribeAsync<TestQueueIntegrationEvent, TestQueueIntegrationEventHandler>(endpointName),
            Times.Once);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task UnsubscribeAsync_ShouldDelegateToTransport()
    {
        await _eventBusService.UnsubscribeAsync<TestQueueIntegrationEvent, TestQueueIntegrationEventHandler>();

        _transportMock.Verify(
            x => x.UnsubscribeAsync<TestQueueIntegrationEvent, TestQueueIntegrationEventHandler>(),
            Times.Once);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task SubscribeDynamicAsync_ShouldDelegateToTransport()
    {
        await _eventBusService.SubscribeDynamicAsync<TestDynamicHandler>("OrderCreated");

        _transportMock.Verify(
            x => x.SubscribeDynamicAsync<TestDynamicHandler>("OrderCreated"),
            Times.Once);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task UnsubscribeDynamicAsync_ShouldDelegateToTransport()
    {
        await _eventBusService.UnsubscribeDynamicAsync<TestDynamicHandler>("OrderCreated");

        _transportMock.Verify(
            x => x.UnsubscribeDynamicAsync<TestDynamicHandler>("OrderCreated"),
            Times.Once);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task SubscribeBatchAsync_ShouldDelegateToTransport()
    {
        var options = new IntegrationEventBatchOptions { MessageLimit = 4 };

        await _eventBusService.SubscribeBatchAsync<TestQueueIntegrationEvent, TestQueueBatchHandler>(options, "batch-ep");

        _transportMock.Verify(
            x => x.SubscribeBatchAsync<TestQueueIntegrationEvent, TestQueueBatchHandler>(options, "batch-ep"),
            Times.Once);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task UnsubscribeBatchAsync_ShouldDelegateToTransport()
    {
        await _eventBusService.UnsubscribeBatchAsync<TestQueueIntegrationEvent, TestQueueBatchHandler>();

        _transportMock.Verify(
            x => x.UnsubscribeBatchAsync<TestQueueIntegrationEvent, TestQueueBatchHandler>(),
            Times.Once);
    }

    private sealed class TestIntegrationEventEnricher : IIntegrationEventEnricher
    {
        public void Enrich(IntegrationEvent integrationEvent)
        {
            integrationEvent.Metadata["enriched"] = "true";
        }
    }

    private sealed class TestQueueIntegrationEventHandler : IIntegrationEventHandler<TestQueueIntegrationEvent>
    {
        public Task Handle(TestQueueIntegrationEvent ev) => Task.CompletedTask;
    }

    private sealed class TestQueueBatchHandler : IIntegrationEventBatchHandler<TestQueueIntegrationEvent>
    {
        public Task Handle(IReadOnlyList<TestQueueIntegrationEvent> integrationEvents) => Task.CompletedTask;
    }

    private sealed class TestDynamicHandler : IDynamicIntegrationEventHandler
    {
        public Task Handle(dynamic eventData) => Task.CompletedTask;
    }
}
