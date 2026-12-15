namespace Cross.EventBus.Tests.Batching;

[TestFixture]
public class EventBatchDispatcherTests
{
    [Test]
    [Category(TestCategory.UNIT)]
    public async Task EnqueueAsync_ShouldFlush_WhenMessageLimitReached()
    {
        var handled = new List<IReadOnlyList<BatchTestIntegrationEvent>>();
        var services = new ServiceCollection();
        services.AddSingleton<RecordingBatchHandler>(
            _ => new RecordingBatchHandler(batch => handled.Add(batch.ToList())));
        services.AddSingleton<IIntegrationEventBatchHandler<BatchTestIntegrationEvent>>(
            sp => sp.GetRequiredService<RecordingBatchHandler>());
        await using var provider = services.BuildServiceProvider();

        var dispatcher = new EventBatchDispatcher();
        var options = new IntegrationEventBatchOptions { MessageLimit = 3, TimeLimit = TimeSpan.FromMinutes(1) };
        var subscription = SubscriptionInfo.Batch(typeof(RecordingBatchHandler), options);

        var tasks = new List<Task>();
        for (var i = 0; i < 3; i++)
        {
            tasks.Add(
                dispatcher.EnqueueAsync(
                    new BatchTestIntegrationEvent { Value = i },
                    subscription,
                    typeof(BatchTestIntegrationEvent),
                    provider.GetRequiredService<IServiceScopeFactory>()));
        }

        await Task.WhenAll(tasks);

        handled.Should().HaveCount(1);
        handled[0].Should().HaveCount(3);
        handled[0].Select(e => e.Value).Should().Equal(0, 1, 2);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task EnqueueAsync_ShouldFlushPartial_WhenTimeLimitElapses()
    {
        var handled = new List<IReadOnlyList<BatchTestIntegrationEvent>>();
        var services = new ServiceCollection();
        services.AddSingleton<RecordingBatchHandler>(
            _ => new RecordingBatchHandler(batch => handled.Add(batch.ToList())));
        services.AddSingleton<IIntegrationEventBatchHandler<BatchTestIntegrationEvent>>(
            sp => sp.GetRequiredService<RecordingBatchHandler>());
        await using var provider = services.BuildServiceProvider();

        var dispatcher = new EventBatchDispatcher();
        var options = new IntegrationEventBatchOptions
        {
            MessageLimit = 10,
            TimeLimit = TimeSpan.FromMilliseconds(80)
        };
        var subscription = SubscriptionInfo.Batch(typeof(RecordingBatchHandler), options);

        var enqueue = dispatcher.EnqueueAsync(
            new BatchTestIntegrationEvent { Value = 42 },
            subscription,
            typeof(BatchTestIntegrationEvent),
            provider.GetRequiredService<IServiceScopeFactory>());

        await enqueue.WaitAsync(TimeSpan.FromSeconds(2));

        handled.Should().HaveCount(1);
        handled[0].Should().ContainSingle().Which.Value.Should().Be(42);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task EnqueueAsync_ShouldFlushSeparately_PerGroupKey()
    {
        var handled = new List<IReadOnlyList<BatchTestIntegrationEvent>>();
        var services = new ServiceCollection();
        services.AddSingleton<RecordingBatchHandler>(
            _ => new RecordingBatchHandler(batch => handled.Add(batch.ToList())));
        services.AddSingleton<IIntegrationEventBatchHandler<BatchTestIntegrationEvent>>(
            sp => sp.GetRequiredService<RecordingBatchHandler>());
        await using var provider = services.BuildServiceProvider();

        var dispatcher = new EventBatchDispatcher();
        var options = new IntegrationEventBatchOptions
        {
            MessageLimit = 2,
            TimeLimit = TimeSpan.FromMinutes(1),
            GroupBy = ev => ((BatchTestIntegrationEvent)ev).Group!
        };
        var subscription = SubscriptionInfo.Batch(typeof(RecordingBatchHandler), options);
        var scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();

        var a1 = dispatcher.EnqueueAsync(new BatchTestIntegrationEvent { Value = 1, Group = "a" }, subscription, typeof(BatchTestIntegrationEvent), scopeFactory);
        var b1 = dispatcher.EnqueueAsync(new BatchTestIntegrationEvent { Value = 10, Group = "b" }, subscription, typeof(BatchTestIntegrationEvent), scopeFactory);
        var a2 = dispatcher.EnqueueAsync(new BatchTestIntegrationEvent { Value = 2, Group = "a" }, subscription, typeof(BatchTestIntegrationEvent), scopeFactory);
        var b2 = dispatcher.EnqueueAsync(new BatchTestIntegrationEvent { Value = 20, Group = "b" }, subscription, typeof(BatchTestIntegrationEvent), scopeFactory);

        await Task.WhenAll(a1, b1, a2, b2);

        handled.Should().HaveCount(2);
        handled.Should().Contain(batch => batch.Select(e => e.Value).SequenceEqual(new[] { 1, 2 }));
        handled.Should().Contain(batch => batch.Select(e => e.Value).SequenceEqual(new[] { 10, 20 }));
    }

    private sealed record BatchTestIntegrationEvent : IntegrationEvent
    {
        public int Value { get; set; }

        public string? Group { get; set; }
    }

    private sealed class RecordingBatchHandler : IIntegrationEventBatchHandler<BatchTestIntegrationEvent>
    {
        private readonly Action<IReadOnlyList<BatchTestIntegrationEvent>> _onHandle;

        public RecordingBatchHandler(Action<IReadOnlyList<BatchTestIntegrationEvent>> onHandle)
        {
            _onHandle = onHandle;
        }

        public Task Handle(IReadOnlyList<BatchTestIntegrationEvent> integrationEvents)
        {
            _onHandle(integrationEvents);
            return Task.CompletedTask;
        }
    }
}
