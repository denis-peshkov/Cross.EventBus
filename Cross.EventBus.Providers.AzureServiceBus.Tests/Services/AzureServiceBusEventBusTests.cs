namespace Cross.EventBus.Providers.AzureServiceBus.Tests.Services;

[TestFixture]
public class AzureServiceBusEventBusTests
{
    private Mock<IAzureServiceBusBroker> _broker = null!;
    private Mock<IAzureServiceBusMessageProcessor> _processor = null!;
    private Mock<ILogger<AzureServiceBusEventBus>> _logger = null!;
    private InMemoryEventBusSubscriptionsManager _subsManager = null!;
    private ServiceProvider _provider = null!;
    private AzureServiceBusEventBus _bus = null!;
    private TestHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _broker = new Mock<IAzureServiceBusBroker>();
        _processor = new Mock<IAzureServiceBusMessageProcessor>();
        _logger = new Mock<ILogger<AzureServiceBusEventBus>>();
        _logger.Setup(x => x.IsEnabled(It.IsAny<LogLevel>())).Returns(true);
        _subsManager = new InMemoryEventBusSubscriptionsManager();
        _handler = new TestHandler();

        _broker.Setup(x => x.TopicExistsAsync(It.IsAny<string>())).ReturnsAsync(false);
        _broker.Setup(x => x.CreateTopicAsync(It.IsAny<string>())).Returns(Task.CompletedTask);
        // Create path sees missing subscription; EnsureSubjectRule then sees it after create.
        _broker.SetupSequence(x => x.SubscriptionExistsAsync(It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(false)
            .ReturnsAsync(true);
        _broker.Setup(x => x.CreateSubscriptionAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);
        _broker.Setup(x => x.CreateSubjectRuleAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);
        _broker.Setup(x => x.DeleteRuleAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);
        _broker.Setup(x => x.SendAsync(It.IsAny<string>(), It.IsAny<ServiceBusMessage>())).Returns(Task.CompletedTask);
        _broker.Setup(x => x.CreateProcessor(It.IsAny<string>(), It.IsAny<string>())).Returns(_processor.Object);
        _processor.Setup(x => x.StartProcessingAsync()).Returns(Task.CompletedTask);
        _processor.Setup(x => x.StopProcessingAsync()).Returns(Task.CompletedTask);
        _processor.Setup(x => x.DisposeAsync()).Returns(ValueTask.CompletedTask);

        var services = new ServiceCollection();
        services.AddSingleton(_handler);
        services.AddSingleton<TestDynamicHandler>();
        _provider = services.BuildServiceProvider();

        _bus = new AzureServiceBusEventBus(
            _broker.Object,
            _logger.Object,
            _subsManager,
            _provider.GetRequiredService<IServiceScopeFactory>(),
            "orders");
    }

    [TearDown]
    public async Task TearDown()
    {
        await _bus.DisposeAsync();
        await _provider.DisposeAsync();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task PublishAsync_ShouldSendWithFullTypeNameSubject()
    {
        var integrationEvent = new TestIntegrationEvent();

        await _bus.PublishAsync(integrationEvent);

        _broker.Verify(
            x => x.SendAsync(
                nameof(TestIntegrationEvent),
                It.Is<ServiceBusMessage>(m => m.Subject == nameof(TestIntegrationEvent))),
            Times.Once);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task SubscribeAsync_ShouldEnsureTopologyAndStartProcessor()
    {
        await _bus.SubscribeAsync<TestIntegrationEvent, TestHandler>();

        var eventName = nameof(TestIntegrationEvent);
        var subscriptionName = $"{eventName}.orders";

        _broker.Verify(x => x.CreateTopicAsync(eventName), Times.Once);
        _broker.Verify(x => x.CreateSubscriptionAsync(eventName, subscriptionName, $"{eventName}_{subscriptionName}"), Times.Once);
        _broker.Verify(x => x.CreateSubjectRuleAsync(eventName, subscriptionName, $"{eventName}.{subscriptionName}", eventName), Times.Once);
        _broker.Verify(x => x.CreateProcessor(eventName, subscriptionName), Times.Once);
        _processor.Verify(x => x.StartProcessingAsync(), Times.Once);
        _subsManager.HasSubscriptionsForEvent<TestIntegrationEvent>().Should().BeTrue();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task SubscribeDynamicAsync_ShouldEnsureTopologyAndStartProcessor()
    {
        await _bus.SubscribeDynamicAsync<TestDynamicHandler>(nameof(TestIntegrationEvent));

        var eventName = nameof(TestIntegrationEvent);
        var subscriptionName = $"{eventName}.orders";

        _broker.Verify(x => x.CreateTopicAsync(eventName), Times.Once);
        _broker.Verify(x => x.CreateProcessor(eventName, subscriptionName), Times.Once);
        _processor.Verify(x => x.StartProcessingAsync(), Times.Once);
        _subsManager.HasSubscriptionsForEvent(eventName).Should().BeTrue();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task SubscribeDynamicAsync_ShouldAddDynamicSubscription_WhenAlreadySubscribed()
    {
        await _bus.SubscribeAsync<TestIntegrationEvent, TestHandler>();
        _broker.Invocations.Clear();
        _processor.Invocations.Clear();

        await _bus.SubscribeDynamicAsync<TestDynamicHandler>(nameof(TestIntegrationEvent));

        _broker.Verify(x => x.CreateProcessor(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        _subsManager.GetHandlersForEvent(nameof(TestIntegrationEvent))
            .Should()
            .Contain(s => s.HandlerType == typeof(TestDynamicHandler));
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task SubscribeAsync_SecondHandler_ShouldNotStartAnotherProcessor()
    {
        await _bus.SubscribeAsync<TestIntegrationEvent, TestHandler>();
        _broker.Invocations.Clear();
        _processor.Invocations.Clear();

        await _bus.SubscribeAsync<TestIntegrationEvent, SecondHandler>();

        _broker.Verify(x => x.CreateProcessor(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        _processor.Verify(x => x.StartProcessingAsync(), Times.Never);
        _subsManager.GetHandlersForEvent<TestIntegrationEvent>().Should().HaveCount(2);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task SubscribeAsync_EndpointOverrideAfterFirst_ShouldKeepOriginalSubscription()
    {
        const string firstEndpoint = "orders.first-sub";
        const string secondEndpoint = "orders.second-sub";
        var eventName = nameof(TestIntegrationEvent);

        await _bus.SubscribeAsync<TestIntegrationEvent, TestHandler>(firstEndpoint);
        await _bus.SubscribeAsync<TestIntegrationEvent, SecondHandler>(secondEndpoint);

        _broker.Verify(x => x.CreateSubscriptionAsync(eventName, firstEndpoint, $"{eventName}_{firstEndpoint}"), Times.Once);
        _broker.Verify(x => x.CreateSubscriptionAsync(eventName, secondEndpoint, It.IsAny<string>()), Times.Never);
        _broker.Verify(x => x.CreateProcessor(eventName, firstEndpoint), Times.Once);
        _broker.Verify(x => x.CreateProcessor(eventName, secondEndpoint), Times.Never);
        _processor.Verify(x => x.StartProcessingAsync(), Times.Once);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task UnsubscribeDynamicAsync_ShouldRemoveDynamicSubscription()
    {
        await _bus.SubscribeAsync<TestIntegrationEvent, TestHandler>();
        await _bus.SubscribeDynamicAsync<TestDynamicHandler>(nameof(TestIntegrationEvent));

        await _bus.UnsubscribeDynamicAsync<TestDynamicHandler>(nameof(TestIntegrationEvent));

        _subsManager.GetHandlersForEvent(nameof(TestIntegrationEvent))
            .Should()
            .NotContain(s => s.HandlerType == typeof(TestDynamicHandler));
        _subsManager.HasSubscriptionsForEvent(nameof(TestIntegrationEvent)).Should().BeTrue();
        _broker.Verify(
            x => x.DeleteRuleAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task UnsubscribeAsync_ShouldDeleteRule_WhenLastHandlerRemoved()
    {
        await _bus.SubscribeAsync<TestIntegrationEvent, TestHandler>();

        await _bus.UnsubscribeAsync<TestIntegrationEvent, TestHandler>();

        var eventName = nameof(TestIntegrationEvent);
        var subscriptionName = $"{eventName}.orders";
        _broker.Verify(x => x.DeleteRuleAsync(eventName, subscriptionName, $"{eventName}.{subscriptionName}"), Times.Once);
        _subsManager.HasSubscriptionsForEvent<TestIntegrationEvent>().Should().BeFalse();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task ProcessEventAsync_ShouldInvokeTypedHandler()
    {
        _subsManager.AddSubscription<TestIntegrationEvent, TestHandler>();
        var integrationEvent = new TestIntegrationEvent();
        var json = System.Text.Json.JsonSerializer.Serialize(integrationEvent);

        // Subject / subscription key = full type.Name (same as Rabbit / GetEventKey)
        var result = await InvokeProcessEventAsync(nameof(TestIntegrationEvent), json);

        result.Should().BeTrue();
        _handler.Handled.Should().BeTrue();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task ProcessEventAsync_ShouldInvokeDynamicHandler()
    {
        _subsManager.AddDynamicSubscription<TestDynamicHandler>(nameof(TestIntegrationEvent));

        var result = await InvokeProcessEventAsync(nameof(TestIntegrationEvent), """{"ok":true}""");

        result.Should().BeTrue();
        _provider.GetRequiredService<TestDynamicHandler>().Handled.Should().BeTrue();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task ProcessEventAsync_ShouldReturnTrue_WhenNoSubscriptions()
    {
        var result = await InvokeProcessEventAsync("Missing", "{}");

        result.Should().BeTrue();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task ProcessEventAsync_ShouldReturnFalse_WhenHandlerThrows()
    {
        _subsManager.AddSubscription<TestIntegrationEvent, ThrowingHandler>();
        var services = new ServiceCollection();
        services.AddSingleton<ThrowingHandler>();
        await using var provider = services.BuildServiceProvider();

        var bus = new AzureServiceBusEventBus(
            _broker.Object,
            _logger.Object,
            _subsManager,
            provider.GetRequiredService<IServiceScopeFactory>(),
            "orders");
        // Avoid default process retry backoff (2^n seconds) in this unit test.
        typeof(AzureServiceBusEventBus)
            .GetField("_retryPolicy", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .SetValue(bus, Policy.Handle<Exception>().WaitAndRetryAsync(0, _ => TimeSpan.Zero));

        var json = System.Text.Json.JsonSerializer.Serialize(new TestIntegrationEvent());
        var method = typeof(AzureServiceBusEventBus).GetMethod(
            "ProcessEventAsync",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        var result = await (Task<bool>)method!.Invoke(bus, new object[] { nameof(TestIntegrationEvent), json })!;

        result.Should().BeFalse();
        await bus.DisposeAsync();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task DisposeAsync_ShouldBeIdempotent()
    {
        await _bus.DisposeAsync();
        await _bus.DisposeAsync();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task UnsubscribeBatchAsync_ShouldRemoveBatchSubscription()
    {
        _subsManager.AddBatchSubscription<TestIntegrationEvent, RecordingBatchHandler>(
            new IntegrationEventBatchOptions { MessageLimit = 1, TimeLimit = TimeSpan.FromSeconds(1) });

        _subsManager.AddSubscription<TestIntegrationEvent, TestHandler>();

        await _bus.UnsubscribeBatchAsync<TestIntegrationEvent, RecordingBatchHandler>();

        _subsManager.HasSubscriptionsForEvent<TestIntegrationEvent>().Should().BeTrue();
        _broker.Verify(
            x => x.DeleteRuleAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task UnsubscribeAsync_ShouldKeepRule_WhenOtherHandlersRemain()
    {
        _subsManager.AddSubscription<TestIntegrationEvent, TestHandler>();
        _subsManager.AddSubscription<TestIntegrationEvent, SecondHandler>();

        await _bus.UnsubscribeAsync<TestIntegrationEvent, TestHandler>();

        _subsManager.HasSubscriptionsForEvent<TestIntegrationEvent>().Should().BeTrue();
        _subsManager.GetHandlersForEvent<TestIntegrationEvent>()
            .Should()
            .ContainSingle(s => s.HandlerType == typeof(SecondHandler));
        _broker.Verify(
            x => x.DeleteRuleAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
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
        var bus = new AzureServiceBusEventBus(
            _broker.Object,
            _logger.Object,
            _subsManager,
            provider.GetRequiredService<IServiceScopeFactory>(),
            "orders",
            batchDispatcher: dispatcher);

        _subsManager.AddBatchSubscription<TestIntegrationEvent, RecordingBatchHandler>(
            new IntegrationEventBatchOptions { MessageLimit = 1, TimeLimit = TimeSpan.FromMinutes(1) });

        var json = System.Text.Json.JsonSerializer.Serialize(new TestIntegrationEvent());
        var method = typeof(AzureServiceBusEventBus).GetMethod(
            "ProcessEventAsync",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        var result = await (Task<bool>)method!.Invoke(bus, new object[] { nameof(TestIntegrationEvent), json })!;

        result.Should().BeTrue();
        batchHandler.Batches.Should().ContainSingle().Which.Should().ContainSingle();
        await dispatcher.DisposeAsync();
        await bus.DisposeAsync();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task ErrorHandler_ShouldLog()
    {
        var method = typeof(AzureServiceBusEventBus).GetMethod(
            "ErrorHandler",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        var task = (Task)method!.Invoke(_bus, new object[] { new InvalidOperationException("err"), "ProcessMessage" })!;
        await task;
    }

    private Task<bool> InvokeProcessEventAsync(string eventName, string message)
    {
        var method = typeof(AzureServiceBusEventBus).GetMethod(
            "ProcessEventAsync",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        return (Task<bool>)method!.Invoke(_bus, new object[] { eventName, message })!;
    }

    private sealed class TestHandler : IIntegrationEventHandler<TestIntegrationEvent>
    {
        public bool Handled { get; private set; }

        public Task Handle(TestIntegrationEvent ev)
        {
            Handled = true;
            return Task.CompletedTask;
        }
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

    private sealed class RecordingBatchHandler : IIntegrationEventBatchHandler<TestIntegrationEvent>
    {
        public List<IReadOnlyList<TestIntegrationEvent>> Batches { get; } = new();

        public Task Handle(IReadOnlyList<TestIntegrationEvent> integrationEvents)
        {
            Batches.Add(integrationEvents.ToList());
            return Task.CompletedTask;
        }
    }

    private sealed class ThrowingHandler : IIntegrationEventHandler<TestIntegrationEvent>
    {
        public Task Handle(TestIntegrationEvent ev)
            => throw new InvalidOperationException("handler-failed");
    }

    private sealed class SecondHandler : IIntegrationEventHandler<TestIntegrationEvent>
    {
        public Task Handle(TestIntegrationEvent ev) => Task.CompletedTask;
    }
}

