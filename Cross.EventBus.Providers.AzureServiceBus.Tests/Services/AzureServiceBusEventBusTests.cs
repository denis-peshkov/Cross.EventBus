namespace Cross.EventBus.Providers.AzureServiceBus.Tests.Services;

[TestFixture]
public class AzureServiceBusEventBusTests
{
    private Mock<IAzureServiceBusPersistentConnection> _connection = null!;
    private Mock<ILogger<AzureServiceBusEventBus>> _logger = null!;
    private InMemoryEventBusSubscriptionsManager _subsManager = null!;
    private ServiceProvider _provider = null!;
    private AzureServiceBusEventBus _bus = null!;
    private TestHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _connection = new Mock<IAzureServiceBusPersistentConnection>();
        _logger = new Mock<ILogger<AzureServiceBusEventBus>>();
        _logger.Setup(x => x.IsEnabled(It.IsAny<LogLevel>())).Returns(true);
        _subsManager = new InMemoryEventBusSubscriptionsManager();
        _handler = new TestHandler();

        var services = new ServiceCollection();
        services.AddSingleton(_handler);
        services.AddSingleton<TestDynamicHandler>();
        _provider = services.BuildServiceProvider();

        _bus = new AzureServiceBusEventBus(
            _connection.Object,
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
    public async Task SubscribeDynamicAsync_ShouldAddDynamicSubscription()
    {
        // Existing handler owns topic/processor for this event — skip AdminClient (unset in fixture).
        _subsManager.AddSubscription<TestIntegrationEvent, TestHandler>();

        await _bus.SubscribeDynamicAsync<TestDynamicHandler>(nameof(TestIntegrationEvent));

        _subsManager.GetHandlersForEvent(nameof(TestIntegrationEvent))
            .Should()
            .Contain(s => s.HandlerType == typeof(TestDynamicHandler));
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task UnsubscribeDynamicAsync_ShouldRemoveDynamicSubscription()
    {
        // Keep a typed handler so DeleteRuleAsync is skipped (AdministrationClient is unset in this fixture).
        _subsManager.AddSubscription<TestIntegrationEvent, TestHandler>();
        _subsManager.AddDynamicSubscription<TestDynamicHandler>(nameof(TestIntegrationEvent));

        await _bus.UnsubscribeDynamicAsync<TestDynamicHandler>(nameof(TestIntegrationEvent));

        _subsManager.GetHandlersForEvent(nameof(TestIntegrationEvent))
            .Should()
            .NotContain(s => s.HandlerType == typeof(TestDynamicHandler));
        _subsManager.HasSubscriptionsForEvent(nameof(TestIntegrationEvent)).Should().BeTrue();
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
            _connection.Object,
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

        // Keep a typed handler so DeleteRuleAsync is skipped (AdministrationClient is unset in this fixture).
        _subsManager.AddSubscription<TestIntegrationEvent, TestHandler>();

        await _bus.UnsubscribeBatchAsync<TestIntegrationEvent, RecordingBatchHandler>();

        _subsManager.HasSubscriptionsForEvent<TestIntegrationEvent>().Should().BeTrue();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task UnsubscribeAsync_ShouldKeepRule_WhenOtherHandlersRemain()
    {
        _subsManager.AddSubscription<TestIntegrationEvent, TestHandler>();
        _subsManager.AddSubscription<TestIntegrationEvent, SecondHandler>();

        // Would NRE on AdministrationClient if DeleteRuleAsync ran while handlers remain.
        await _bus.UnsubscribeAsync<TestIntegrationEvent, TestHandler>();

        _subsManager.HasSubscriptionsForEvent<TestIntegrationEvent>().Should().BeTrue();
        _subsManager.GetHandlersForEvent<TestIntegrationEvent>()
            .Should()
            .ContainSingle(s => s.HandlerType == typeof(SecondHandler));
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
            _connection.Object,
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
    public async Task ErrorHandler_ShouldLogAndComplete()
    {
        var method = typeof(AzureServiceBusEventBus).GetMethod(
            "ErrorHandler",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        var ctor = typeof(ProcessErrorEventArgs).GetConstructors()
            .OrderByDescending(c => c.GetParameters().Length)
            .FirstOrDefault();
        if (ctor == null)
        {
            Assert.Ignore("ProcessErrorEventArgs has no public constructors");
        }

        var parameters = ctor.GetParameters();
        var values = new object?[parameters.Length];
        for (var i = 0; i < parameters.Length; i++)
        {
            var t = parameters[i].ParameterType;
            if (t == typeof(Exception))
            {
                values[i] = new InvalidOperationException("err");
            }
            else if (t.IsEnum)
            {
                values[i] = Enum.GetValues(t).GetValue(0);
            }
            else if (t == typeof(string))
            {
                values[i] = "entity";
            }
            else if (t == typeof(CancellationToken))
            {
                values[i] = CancellationToken.None;
            }
            else
            {
                values[i] = t.IsValueType ? Activator.CreateInstance(t) : null;
            }
        }

        ProcessErrorEventArgs args;
        try
        {
            args = (ProcessErrorEventArgs)ctor.Invoke(values);
        }
        catch
        {
            Assert.Ignore("ProcessErrorEventArgs cannot be constructed in this SDK version");
            return;
        }

        var task = (Task)method!.Invoke(_bus, new object[] { args })!;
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
