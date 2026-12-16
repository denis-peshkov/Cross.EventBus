namespace Cross.EventBus.Providers.RabbitMQ.Tests.Services;

[TestFixture]
public class RabbitMqEventBusTests
{
    private Mock<IRabbitMqPersistentConnection> _connection = null!;
    private Mock<IModel> _channel = null!;
    private Mock<IBasicProperties> _properties = null!;
    private Mock<ILogger<RabbitMqEventBus>> _logger = null!;
    private InMemoryEventBusSubscriptionsManager _subsManager = null!;
    private ServiceProvider _provider = null!;
    private RabbitMqEventBus _bus = null!;
    private TestIntegrationEventHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _connection = new Mock<IRabbitMqPersistentConnection>();
        _channel = new Mock<IModel>();
        _properties = new Mock<IBasicProperties>();
        _logger = new Mock<ILogger<RabbitMqEventBus>>();
        _logger.Setup(x => x.IsEnabled(It.IsAny<LogLevel>())).Returns(true);
        _subsManager = new InMemoryEventBusSubscriptionsManager();
        _handler = new TestIntegrationEventHandler();

        _connection.SetupGet(x => x.IsConnected).Returns(true);
        _connection.Setup(x => x.TryConnect()).Returns(true);
        _connection.Setup(x => x.CreateChannel()).Returns(_channel.Object);
        _channel.Setup(x => x.CreateBasicProperties()).Returns(_properties.Object);

        var services = new ServiceCollection();
        services.AddSingleton(_handler);
        services.AddSingleton<TestDynamicHandler>();
        services.AddSingleton<IIntegrationEventHandlerBehavior, ThrowingBehavior>();
        _provider = services.BuildServiceProvider();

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
    public async Task PublishAsync_ShouldDeclareExchangeAndPublish()
    {
        var integrationEvent = new TestIntegrationEvent();

        await _bus.PublishAsync(integrationEvent);

        _channel.Verify(x => x.ConfirmSelect(), Times.Once);
        _channel.Verify(
            x => x.ExchangeDeclare(nameof(TestIntegrationEvent), "topic", false, false, null),
            Times.Once);
        _channel.Verify(
            x => x.BasicPublish(
                nameof(TestIntegrationEvent),
                nameof(TestIntegrationEvent),
                true,
                _properties.Object,
                It.IsAny<ReadOnlyMemory<byte>>()),
            Times.Once);
        _channel.Verify(x => x.WaitForConfirmsOrDie(TimeSpan.FromSeconds(30)), Times.Once);
        _properties.VerifySet(x => x.DeliveryMode = 2);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task PublishAsync_ShouldThrow_WhenMessageIsUnroutable()
    {
        _channel
            .Setup(x => x.BasicPublish(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<bool>(),
                It.IsAny<IBasicProperties>(),
                It.IsAny<ReadOnlyMemory<byte>>()))
            .Callback(() =>
            {
                _channel.Raise(
                    m => m.BasicReturn += null,
                    _channel.Object,
                    new BasicReturnEventArgs
                    {
                        ReplyCode = 312,
                        ReplyText = "NO_ROUTE",
                        Exchange = nameof(TestIntegrationEvent),
                        RoutingKey = nameof(TestIntegrationEvent),
                    });
            });

        Func<Task> act = () => _bus.PublishAsync(new TestIntegrationEvent());

        await act.Should()
            .ThrowAsync<InvalidOperationException>()
            .WithMessage("*Unroutable message*TestIntegrationEvent*");
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task PublishAsync_ShouldConnect_WhenDisconnected()
    {
        _connection.SetupSequence(x => x.IsConnected).Returns(false).Returns(true);

        await _bus.PublishAsync(new TestIntegrationEvent());

        _connection.Verify(x => x.TryConnect(), Times.AtLeastOnce);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task SubscribeAsync_ShouldBindQueueAndStartConsume()
    {
        await _bus.SubscribeAsync<TestIntegrationEvent, TestIntegrationEventHandler>();

        _channel.Verify(
            x => x.ExchangeDeclare(nameof(TestIntegrationEvent), "topic", false, false, null),
            Times.Once);
        _channel.Verify(
            x => x.QueueDeclare($"{nameof(TestIntegrationEvent)}.orders", true, false, false, null),
            Times.Once);
        _channel.Verify(
            x => x.QueueBind(
                $"{nameof(TestIntegrationEvent)}.orders",
                nameof(TestIntegrationEvent),
                nameof(TestIntegrationEvent),
                null),
            Times.Once);
        _channel.Verify(
            x => x.BasicConsume(
                $"{nameof(TestIntegrationEvent)}.orders",
                false,
                It.IsAny<string>(),
                It.IsAny<bool>(),
                It.IsAny<bool>(),
                It.IsAny<IDictionary<string, object>>(),
                It.IsAny<IBasicConsumer>()),
            Times.Once);
        _subsManager.HasSubscriptionsForEvent<TestIntegrationEvent>().Should().BeTrue();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task SubscribeDynamicAsync_ShouldAddDynamicSubscription()
    {
        await _bus.SubscribeDynamicAsync<TestDynamicHandler>(nameof(TestIntegrationEvent));

        _subsManager.HasSubscriptionsForEvent(nameof(TestIntegrationEvent)).Should().BeTrue();
        _channel.Verify(
            x => x.BasicConsume(
                $"{nameof(TestIntegrationEvent)}.orders",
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
    public async Task SubscribeAsync_SecondHandler_ShouldNotStartAnotherBasicConsume()
    {
        await _bus.SubscribeAsync<TestIntegrationEvent, TestIntegrationEventHandler>();
        await _bus.SubscribeAsync<TestIntegrationEvent, TestIntegrationOtherEventHandler>();

        _channel.Verify(
            x => x.BasicConsume(
                $"{nameof(TestIntegrationEvent)}.orders",
                false,
                It.IsAny<string>(),
                It.IsAny<bool>(),
                It.IsAny<bool>(),
                It.IsAny<IDictionary<string, object>>(),
                It.IsAny<IBasicConsumer>()),
            Times.Once);
        _subsManager.GetHandlersForEvent<TestIntegrationEvent>().Should().HaveCount(2);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task UnsubscribeAsync_ShouldRemoveSubscription_AndCloseChannelWhenEmpty()
    {
        await _bus.SubscribeAsync<TestIntegrationEvent, TestIntegrationEventHandler>();

        await _bus.UnsubscribeAsync<TestIntegrationEvent, TestIntegrationEventHandler>();

        _subsManager.HasSubscriptionsForEvent<TestIntegrationEvent>().Should().BeFalse();
        _channel.Verify(
            x => x.QueueUnbind(
                $"{nameof(TestIntegrationEvent)}.orders",
                nameof(TestIntegrationEvent),
                nameof(TestIntegrationEvent),
                null),
            Times.Once);
        _channel.Verify(x => x.Close(), Times.Once);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task UnsubscribeDynamicAsync_ShouldRemoveDynamicSubscription()
    {
        await _bus.SubscribeDynamicAsync<TestDynamicHandler>(nameof(TestIntegrationEvent));

        await _bus.UnsubscribeDynamicAsync<TestDynamicHandler>(nameof(TestIntegrationEvent));

        _subsManager.HasSubscriptionsForEvent(nameof(TestIntegrationEvent)).Should().BeFalse();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task ProcessEventAsync_ShouldInvokeTypedHandler()
    {
        await _bus.SubscribeAsync<TestIntegrationEvent, TestIntegrationEventHandler>();
        var integrationEvent = new TestIntegrationEvent();
        var json = System.Text.Json.JsonSerializer.Serialize(integrationEvent);

        await InvokeProcessEventAsync(nameof(TestIntegrationEvent), json);

        _handler.Handled.Should().BeTrue();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task ProcessEventAsync_ShouldInvokeDynamicHandler()
    {
        await _bus.SubscribeDynamicAsync<TestDynamicHandler>(nameof(TestIntegrationEvent));

        await InvokeProcessEventAsync(nameof(TestIntegrationEvent), """{"id":"00000000-0000-0000-0000-000000000001"}""");

        _provider.GetRequiredService<TestDynamicHandler>().Handled.Should().BeTrue();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task ProcessEventAsync_ShouldLogWarning_WhenNoSubscription()
    {
        await InvokeProcessEventAsync("UnknownEvent", "{}");

        _logger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeastOnce);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task ConsumerReceived_ShouldNack_WhenHandlerThrows()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ThrowingHandler>();
        await using var provider = services.BuildServiceProvider();

        var bus = new RabbitMqEventBus(
            _connection.Object,
            _logger.Object,
            provider.GetRequiredService<IServiceScopeFactory>(),
            _subsManager,
            serviceName: "orders",
            retryCount: 0);
        await bus.SubscribeAsync<TestIntegrationEvent, ThrowingHandler>();

        var consumer = new AsyncEventingBasicConsumer(_channel.Object);
        var json = System.Text.Json.JsonSerializer.Serialize(new TestIntegrationEvent());
        var body = System.Text.Encoding.UTF8.GetBytes(json);
        var args = new BasicDeliverEventArgs(
            consumerTag: "ctag",
            deliveryTag: 42,
            redelivered: false,
            exchange: nameof(TestIntegrationEvent),
            routingKey: nameof(TestIntegrationEvent),
            properties: _properties.Object,
            body: body);

        await InvokeConsumerReceived(bus, consumer, args);

        _channel.Verify(x => x.BasicAck(42, false), Times.Never);
        _channel.Verify(x => x.BasicNack(42, false, true), Times.Once);
        bus.Dispose();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void Dispose_ShouldClearChannelsAndSubscriptions()
    {
        _bus.SubscribeAsync<TestIntegrationEvent, TestIntegrationEventHandler>().GetAwaiter().GetResult();

        _bus.Dispose();

        _channel.Verify(x => x.Dispose(), Times.AtLeastOnce);
        _subsManager.IsEmpty.Should().BeTrue();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void StartBasicConsume_ShouldLogError_WhenChannelMissing()
    {
        var method = typeof(RabbitMqEventBus).GetMethod(
            "StartBasicConsume",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        method!.Invoke(_bus, new object[] { "MissingEvent" });

        _logger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeastOnce);
    }

    private Task InvokeProcessEventAsync(string eventName, string message)
    {
        var method = typeof(RabbitMqEventBus).GetMethod(
            "ProcessEventAsync",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        return (Task)method!.Invoke(_bus, new object[] { eventName, message })!;
    }

    private static Task InvokeConsumerReceived(RabbitMqEventBus bus, object sender, BasicDeliverEventArgs args)
    {
        var method = typeof(RabbitMqEventBus).GetMethod(
            "Consumer_Received",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        return (Task)method!.Invoke(bus, new object[] { sender, args })!;
    }

    private sealed class TestDynamicHandler : IDynamicIntegrationEventHandler
    {
        public bool Handled { get; private set; }

        public Task Handle(dynamic eventData)
        {
            Handled = true;
            return Task.CompletedTask;
        }
    }

    private sealed class ThrowingBehavior : IIntegrationEventHandlerBehavior
    {
        public void Handle(IntegrationEvent integrationEvent)
            => throw new InvalidOperationException("behavior failed");
    }

    private sealed class ThrowingHandler : IIntegrationEventHandler<TestIntegrationEvent>
    {
        public Task Handle(TestIntegrationEvent ev)
            => throw new InvalidOperationException("handler-failed");
    }
}
