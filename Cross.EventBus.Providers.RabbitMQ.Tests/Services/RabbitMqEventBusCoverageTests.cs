namespace Cross.EventBus.Providers.RabbitMQ.Tests.Services;

[TestFixture]
public class RabbitMqEventBusCoverageTests
{
    private Mock<IRabbitMqPersistentConnection> _connection = null!;
    private Mock<IModel> _channel = null!;
    private Mock<IBasicProperties> _properties = null!;
    private Mock<ILogger<RabbitMqEventBus>> _logger = null!;
    private InMemoryEventBusSubscriptionsManager _subsManager = null!;
    private ServiceProvider _provider = null!;
    private RabbitMqEventBus _bus = null!;

    [SetUp]
    public void SetUp()
    {
        _connection = new Mock<IRabbitMqPersistentConnection>();
        _channel = new Mock<IModel>();
        _properties = new Mock<IBasicProperties>();
        _logger = new Mock<ILogger<RabbitMqEventBus>>();
        _logger.Setup(x => x.IsEnabled(It.IsAny<LogLevel>())).Returns(true);
        _subsManager = new InMemoryEventBusSubscriptionsManager();

        _connection.SetupGet(x => x.IsConnected).Returns(true);
        _connection.Setup(x => x.TryConnect()).Returns(true);
        _connection.Setup(x => x.CreateChannel()).Returns(_channel.Object);
        _channel.Setup(x => x.CreateBasicProperties()).Returns(_properties.Object);

        var services = new ServiceCollection();
        // no handlers registered — ProcessEvent should early-return when handler is null
        _provider = services.BuildServiceProvider();

        _bus = new RabbitMqEventBus(
            _connection.Object,
            _logger.Object,
            _provider.GetRequiredService<IServiceScopeFactory>(),
            _subsManager,
            serviceName: "orders",
            retryCount: 2);
    }

    [TearDown]
    public void TearDown()
    {
        _bus.Dispose();
        _provider.Dispose();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task PublishAsync_ShouldRetry_WhenBrokerUnreachableThenSucceeds()
    {
        _connection
            .SetupSequence(x => x.CreateChannel())
            .Throws(new BrokerUnreachableException(new Exception("down")))
            .Returns(_channel.Object);

        await _bus.PublishAsync(new TestIntegrationEvent());

        _channel.Verify(
            x => x.BasicPublish(
                nameof(TestIntegrationEvent),
                nameof(TestIntegrationEvent),
                true,
                _properties.Object,
                It.IsAny<ReadOnlyMemory<byte>>()),
            Times.Once);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task ProcessEventAsync_ShouldSkip_WhenTypedHandlerNotRegistered()
    {
        _subsManager.AddSubscription<TestIntegrationEvent, TestIntegrationEventHandler>();
        var json = System.Text.Json.JsonSerializer.Serialize(new TestIntegrationEvent());

        await InvokeProcessEventAsync(nameof(TestIntegrationEvent), json);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task ProcessEventAsync_ShouldSkip_WhenDynamicHandlerNotRegistered()
    {
        _subsManager.AddDynamicSubscription<MissingDynamicHandler>(nameof(TestIntegrationEvent));

        await InvokeProcessEventAsync(nameof(TestIntegrationEvent), """{"ok":true}""");
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task SubscribeAsync_ShouldTryConnect_WhenDisconnected()
    {
        _connection.SetupSequence(x => x.IsConnected).Returns(false).Returns(true).Returns(true).Returns(true);

        await _bus.SubscribeAsync<TestIntegrationEvent, TestIntegrationEventHandler>();

        _connection.Verify(x => x.TryConnect(), Times.AtLeastOnce);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task ConsumerReceived_ShouldNack_WhenProcessThrows()
    {
        _subsManager.AddSubscription<TestIntegrationEvent, TestIntegrationEventHandler>();
        var consumer = new AsyncEventingBasicConsumer(_channel.Object);
        // invalid JSON for typed handler path after subscribe key exists
        var args = new BasicDeliverEventArgs(
            "ctag",
            7,
            false,
            nameof(TestIntegrationEvent),
            nameof(TestIntegrationEvent),
            _properties.Object,
            System.Text.Encoding.UTF8.GetBytes("not-json"));

        await InvokeConsumerReceived(consumer, args);

        _channel.Verify(x => x.BasicAck(7, false), Times.Never);
        _channel.Verify(x => x.BasicNack(7, false, true), Times.Once);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task Unsubscribe_ShouldTryConnect_WhenDisconnectedOnEventRemoved()
    {
        await _bus.SubscribeAsync<TestIntegrationEvent, TestIntegrationEventHandler>();
        _connection.SetupGet(x => x.IsConnected).Returns(false);

        await _bus.UnsubscribeAsync<TestIntegrationEvent, TestIntegrationEventHandler>();

        _connection.Verify(x => x.TryConnect(), Times.AtLeastOnce);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task ProcessEventAsync_ShouldEnqueue_WhenBatchSubscription()
    {
        var batchHandler = new RecordingBatchHandler();
        var services = new ServiceCollection();
        services.AddSingleton(batchHandler);
        await using var provider = services.BuildServiceProvider();

        var dispatcher = new EventBatchDispatcher();
        var bus = new RabbitMqEventBus(
            _connection.Object,
            _logger.Object,
            provider.GetRequiredService<IServiceScopeFactory>(),
            _subsManager,
            serviceName: "orders",
            retryCount: 2,
            batchDispatcher: dispatcher);

        await bus.SubscribeBatchAsync<TestIntegrationEvent, RecordingBatchHandler>(
            new IntegrationEventBatchOptions { MessageLimit = 1, TimeLimit = TimeSpan.FromMinutes(1) });

        var json = System.Text.Json.JsonSerializer.Serialize(new TestIntegrationEvent());
        var method = typeof(RabbitMqEventBus).GetMethod(
            "ProcessEventAsync",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        await (Task)method!.Invoke(bus, new object[] { nameof(TestIntegrationEvent), json })!;

        batchHandler.Batches.Should().ContainSingle().Which.Should().ContainSingle();
        await dispatcher.DisposeAsync();
        bus.Dispose();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task SubscribeBatchAsync_ShouldBindQueue_WhenConnected()
    {
        await _bus.SubscribeBatchAsync<TestIntegrationEvent, RecordingBatchHandler>(
            new IntegrationEventBatchOptions { MessageLimit = 2, TimeLimit = TimeSpan.FromSeconds(1) });

        _channel.Verify(
            x => x.QueueBind(
                $"{nameof(TestIntegrationEvent)}.orders",
                nameof(TestIntegrationEvent),
                nameof(TestIntegrationEvent),
                null),
            Times.Once);
        _subsManager.HasSubscriptionsForEvent<TestIntegrationEvent>().Should().BeTrue();
        _subsManager.GetHandlersForEvent<TestIntegrationEvent>().Single().IsBatch.Should().BeTrue();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task SubscribeBatchAsync_WithEndpointName_ShouldOverrideQueueName()
    {
        const string endpointName = "custom-batch-queue";

        await _bus.SubscribeBatchAsync<TestIntegrationEvent, RecordingBatchHandler>(
            new IntegrationEventBatchOptions { MessageLimit = 2, TimeLimit = TimeSpan.FromSeconds(1) },
            endpointName);

        _channel.Verify(
            x => x.QueueBind(endpointName, nameof(TestIntegrationEvent), nameof(TestIntegrationEvent), null),
            Times.Once);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task UnsubscribeBatchAsync_ShouldRemoveBatchSubscription()
    {
        await _bus.SubscribeBatchAsync<TestIntegrationEvent, RecordingBatchHandler>(
            new IntegrationEventBatchOptions { MessageLimit = 2, TimeLimit = TimeSpan.FromSeconds(1) });

        await _bus.UnsubscribeBatchAsync<TestIntegrationEvent, RecordingBatchHandler>();

        _subsManager.HasSubscriptionsForEvent<TestIntegrationEvent>().Should().BeFalse();
    }

    private Task InvokeProcessEventAsync(string eventName, string message)
    {
        var method = typeof(RabbitMqEventBus).GetMethod(
            "ProcessEventAsync",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        return (Task)method!.Invoke(_bus, new object[] { eventName, message })!;
    }

    private Task InvokeConsumerReceived(object sender, BasicDeliverEventArgs args)
    {
        var method = typeof(RabbitMqEventBus).GetMethod(
            "Consumer_Received",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        return (Task)method!.Invoke(_bus, new object[] { sender, args })!;
    }

    private sealed class MissingDynamicHandler : IDynamicIntegrationEventHandler
    {
        public Task Handle(dynamic eventData) => Task.CompletedTask;
    }

    private sealed class RecordingBatchHandler : IIntegrationEventBatchHandler<TestIntegrationEvent>
    {
        public List<IReadOnlyList<TestIntegrationEvent>> Batches { get; } = new();

        public Task Handle(IReadOnlyList<TestIntegrationEvent> integrationEvents)
        {
            Batches.Add(integrationEvents.ToList());
            return Task.CompletedTask;
        }
    }
}

