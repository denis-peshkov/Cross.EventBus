namespace Cross.EventBus.Providers.RabbitMQ.Tests.Services;

[TestFixture]
public class RabbitMqEventBusEndpointNameTests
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

        _provider = new ServiceCollection().BuildServiceProvider();
        _bus = new RabbitMqEventBus(
            _connection.Object,
            _logger.Object,
            _provider.GetRequiredService<IServiceScopeFactory>(),
            _subsManager,
            serviceName: "orders",
            retryCount: 1);
    }

    [TearDown]
    public void TearDown()
    {
        _bus.Dispose();
        _provider.Dispose();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task SubscribeAsync_WithoutEndpoint_ShouldUseDefaultQueueName()
    {
        await _bus.SubscribeAsync<TestIntegrationEvent, TestIntegrationEventHandler>();

        var queueName = $"{nameof(TestIntegrationEvent)}.orders";
        _channel.Verify(x => x.QueueDeclare(queueName, true, false, false, null), Times.Once);
        _channel.Verify(
            x => x.QueueBind(queueName, nameof(TestIntegrationEvent), nameof(TestIntegrationEvent), null),
            Times.Once);
        _channel.Verify(
            x => x.BasicConsume(
                queueName,
                false,
                It.IsAny<string>(),
                It.IsAny<bool>(),
                It.IsAny<bool>(),
                It.IsAny<IDictionary<string, object>>(),
                It.IsAny<IBasicConsumer>()),
            Times.Once);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task SubscribeAsync_WithEndpointName_ShouldUseOverrideQueueName()
    {
        const string endpointName = "ordering.order-started";

        await _bus.SubscribeAsync<TestIntegrationEvent, TestIntegrationEventHandler>(endpointName);

        _channel.Verify(x => x.QueueDeclare(endpointName, true, false, false, null), Times.Once);
        _channel.Verify(
            x => x.QueueBind(endpointName, nameof(TestIntegrationEvent), nameof(TestIntegrationEvent), null),
            Times.Once);
        _channel.Verify(
            x => x.BasicConsume(
                endpointName,
                false,
                It.IsAny<string>(),
                It.IsAny<bool>(),
                It.IsAny<bool>(),
                It.IsAny<IDictionary<string, object>>(),
                It.IsAny<IBasicConsumer>()),
            Times.Once);
        _channel.Verify(
            x => x.QueueDeclare($"{nameof(TestIntegrationEvent)}.orders", true, false, false, null),
            Times.Never);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task SubscribeAsync_WithFormatter_ShouldUseFormattedQueueName()
    {
        _bus.Dispose();
        _bus = new RabbitMqEventBus(
            _connection.Object,
            _logger.Object,
            _provider.GetRequiredService<IServiceScopeFactory>(),
            _subsManager,
            serviceName: "orders",
            retryCount: 1,
            endpointNameFormatter: new KebabCaseEndpointNameFormatter(prefix: "ordering"));

        await _bus.SubscribeAsync<TestIntegrationEvent, TestIntegrationEventHandler>();

        var queueName = new KebabCaseEndpointNameFormatter(prefix: "ordering")
            .Format(nameof(TestIntegrationEvent), "orders");
        _channel.Verify(x => x.QueueDeclare(queueName, true, false, false, null), Times.Once);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task SubscribeAsync_WithEndpointName_ShouldOverrideFormatter()
    {
        _bus.Dispose();
        var formatter = new KebabCaseEndpointNameFormatter(prefix: "ordering");
        _bus = new RabbitMqEventBus(
            _connection.Object,
            _logger.Object,
            _provider.GetRequiredService<IServiceScopeFactory>(),
            _subsManager,
            serviceName: "orders",
            retryCount: 1,
            endpointNameFormatter: formatter);

        const string endpointName = "explicit-queue";
        await _bus.SubscribeAsync<TestIntegrationEvent, TestIntegrationEventHandler>(endpointName);

        _channel.Verify(x => x.QueueDeclare(endpointName, true, false, false, null), Times.Once);
        _channel.Verify(
            x => x.QueueDeclare(formatter.Format(nameof(TestIntegrationEvent), "orders"), true, false, false, null),
            Times.Never);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task SubscribeAsync_EndpointOverrideAfterFirst_ShouldKeepOriginalQueue()
    {
        const string firstEndpoint = "orders.first-queue";
        const string secondEndpoint = "orders.second-queue";

        await _bus.SubscribeAsync<TestIntegrationEvent, TestIntegrationEventHandler>(firstEndpoint);
        await _bus.SubscribeAsync<TestIntegrationEvent, TestIntegrationOtherEventHandler>(secondEndpoint);

        _channel.Verify(x => x.QueueDeclare(firstEndpoint, true, false, false, null), Times.Once);
        _channel.Verify(x => x.QueueDeclare(secondEndpoint, true, false, false, null), Times.Never);
        _channel.Verify(
            x => x.BasicConsume(
                firstEndpoint,
                false,
                It.IsAny<string>(),
                It.IsAny<bool>(),
                It.IsAny<bool>(),
                It.IsAny<IDictionary<string, object>>(),
                It.IsAny<IBasicConsumer>()),
            Times.Once);
    }
}
