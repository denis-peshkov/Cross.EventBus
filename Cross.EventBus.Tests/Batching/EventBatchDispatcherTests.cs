namespace Cross.EventBus.Tests.Batching;

[TestFixture]
public class EventBatchDispatcherTests
{
    [Test]
    [Category(TestCategory.UNIT)]
    public async Task EnqueueAsync_ShouldFlush_WhenMessageLimitReached()
    {
        var handled = new List<IReadOnlyList<BatchTestIntegrationEvent>>();
        await using var provider = BuildProvider(handled);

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
        await using var provider = BuildProvider(handled);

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
        await using var provider = BuildProvider(handled);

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

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task DisposeAsync_ShouldFlushRemaining_AndRejectFurtherEnqueue()
    {
        var handled = new List<IReadOnlyList<BatchTestIntegrationEvent>>();
        await using var provider = BuildProvider(handled);

        var dispatcher = new EventBatchDispatcher();
        var options = new IntegrationEventBatchOptions
        {
            MessageLimit = 10,
            TimeLimit = TimeSpan.FromMinutes(1)
        };
        var subscription = SubscriptionInfo.Batch(typeof(RecordingBatchHandler), options);
        var scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();

        var pending = dispatcher.EnqueueAsync(
            new BatchTestIntegrationEvent { Value = 7 },
            subscription,
            typeof(BatchTestIntegrationEvent),
            scopeFactory);

        await dispatcher.DisposeAsync();
        await pending.WaitAsync(TimeSpan.FromSeconds(2));

        handled.Should().ContainSingle().Which.Should().ContainSingle().Which.Value.Should().Be(7);

        Action act = () => _ = dispatcher.EnqueueAsync(
            new BatchTestIntegrationEvent { Value = 8 },
            subscription,
            typeof(BatchTestIntegrationEvent),
            scopeFactory);

        act.Should().Throw<ObjectDisposedException>();

        await dispatcher.DisposeAsync();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task DisposeAsync_ShouldAwaitInFlightFlush_BeforeCompleting()
    {
        var flushStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFlush = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var handled = new List<IReadOnlyList<BatchTestIntegrationEvent>>();

        var services = new ServiceCollection();
        services.AddSingleton<BlockingBatchHandler>(
            _ => new BlockingBatchHandler(flushStarted, releaseFlush, handled));
        await using var provider = services.BuildServiceProvider();

        var dispatcher = new EventBatchDispatcher();
        var options = new IntegrationEventBatchOptions
        {
            MessageLimit = 2,
            TimeLimit = TimeSpan.FromMinutes(1),
            ConcurrencyLimit = 1
        };
        var subscription = SubscriptionInfo.Batch(typeof(BlockingBatchHandler), options);
        var scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();

        var first = dispatcher.EnqueueAsync(
            new BatchTestIntegrationEvent { Value = 1 },
            subscription,
            typeof(BatchTestIntegrationEvent),
            scopeFactory);
        var second = dispatcher.EnqueueAsync(
            new BatchTestIntegrationEvent { Value = 2 },
            subscription,
            typeof(BatchTestIntegrationEvent),
            scopeFactory);

        await flushStarted.Task.WaitAsync(TimeSpan.FromSeconds(2));

        var disposeTask = dispatcher.DisposeAsync().AsTask();
        await Task.Delay(100);
        disposeTask.IsCompleted.Should().BeFalse("dispose must wait for the in-flight flush, not only leftover pending");

        releaseFlush.TrySetResult();
        await disposeTask.WaitAsync(TimeSpan.FromSeconds(2));
        await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(2));

        handled.Should().ContainSingle().Which.Select(e => e.Value).Should().Equal(1, 2);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void EnqueueAsync_ShouldThrow_WhenArgumentsInvalid()
    {
        var dispatcher = new EventBatchDispatcher();
        var options = new IntegrationEventBatchOptions { MessageLimit = 2, TimeLimit = TimeSpan.FromSeconds(1) };
        var batchSubscription = SubscriptionInfo.Batch(typeof(RecordingBatchHandler), options);
        var typedSubscription = SubscriptionInfo.Typed(typeof(RecordingBatchHandler));
        var scopeFactory = new ServiceCollection().BuildServiceProvider().GetRequiredService<IServiceScopeFactory>();
        var ev = new BatchTestIntegrationEvent();

        Action actEvent = () => _ = dispatcher.EnqueueAsync(null!, batchSubscription, typeof(BatchTestIntegrationEvent), scopeFactory);
        Action actSubscription = () => _ = dispatcher.EnqueueAsync(ev, null!, typeof(BatchTestIntegrationEvent), scopeFactory);
        Action actNotBatch = () => _ = dispatcher.EnqueueAsync(ev, typedSubscription, typeof(BatchTestIntegrationEvent), scopeFactory);
        Action actEventType = () => _ = dispatcher.EnqueueAsync(ev, batchSubscription, null!, scopeFactory);
        Action actScope = () => _ = dispatcher.EnqueueAsync(ev, batchSubscription, typeof(BatchTestIntegrationEvent), null!);

        actEvent.Should().Throw<ArgumentNullException>().WithParameterName("integrationEvent");
        actSubscription.Should().Throw<ArgumentNullException>().WithParameterName("subscription");
        actNotBatch.Should().Throw<ArgumentException>().WithParameterName("subscription");
        actEventType.Should().Throw<ArgumentNullException>().WithParameterName("eventType");
        actScope.Should().Throw<ArgumentNullException>().WithParameterName("scopeFactory");
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task EnqueueAsync_ShouldFault_WhenBatchHandlerMissingFromDi()
    {
        var services = new ServiceCollection();
        await using var provider = services.BuildServiceProvider();

        var dispatcher = new EventBatchDispatcher();
        var options = new IntegrationEventBatchOptions { MessageLimit = 1, TimeLimit = TimeSpan.FromMinutes(1) };
        var subscription = SubscriptionInfo.Batch(typeof(RecordingBatchHandler), options);

        var enqueue = dispatcher.EnqueueAsync(
            new BatchTestIntegrationEvent { Value = 1 },
            subscription,
            typeof(BatchTestIntegrationEvent),
            provider.GetRequiredService<IServiceScopeFactory>());

        var act = async () => await enqueue;
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*RecordingBatchHandler*");
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task EnqueueAsync_ShouldFault_WhenBatchHandlerThrows()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ThrowingBatchHandler>();
        await using var provider = services.BuildServiceProvider();

        var dispatcher = new EventBatchDispatcher();
        var options = new IntegrationEventBatchOptions { MessageLimit = 1, TimeLimit = TimeSpan.FromMinutes(1) };
        var subscription = SubscriptionInfo.Batch(typeof(ThrowingBatchHandler), options);

        var enqueue = dispatcher.EnqueueAsync(
            new BatchTestIntegrationEvent { Value = 1 },
            subscription,
            typeof(BatchTestIntegrationEvent),
            provider.GetRequiredService<IServiceScopeFactory>());

        // Handle is invoked via reflection — failure is wrapped in TargetInvocationException.
        var act = async () => await enqueue;
        var thrown = await act.Should().ThrowAsync<System.Reflection.TargetInvocationException>();
        thrown.Which.InnerException.Should().BeOfType<InvalidOperationException>()
            .Which.Message.Should().Be("batch-handler-failed");
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task EnqueueAsync_ShouldCancel_WhenTokenCancelledBeforeFlush()
    {
        var handled = new List<IReadOnlyList<BatchTestIntegrationEvent>>();
        await using var provider = BuildProvider(handled);

        var dispatcher = new EventBatchDispatcher();
        var options = new IntegrationEventBatchOptions
        {
            MessageLimit = 10,
            TimeLimit = TimeSpan.FromMinutes(1)
        };
        var subscription = SubscriptionInfo.Batch(typeof(RecordingBatchHandler), options);
        using var cts = new CancellationTokenSource();

        var enqueue = dispatcher.EnqueueAsync(
            new BatchTestIntegrationEvent { Value = 1 },
            subscription,
            typeof(BatchTestIntegrationEvent),
            provider.GetRequiredService<IServiceScopeFactory>(),
            cts.Token);

        cts.Cancel();

        var act = async () => await enqueue;
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task EnqueueAsync_ShouldReclaimIdleBuckets_AfterGroupByFlush()
    {
        var handled = new List<IReadOnlyList<BatchTestIntegrationEvent>>();
        await using var provider = BuildProvider(handled);

        var dispatcher = new EventBatchDispatcher();
        var options = new IntegrationEventBatchOptions
        {
            MessageLimit = 1,
            TimeLimit = TimeSpan.FromMinutes(1),
            GroupBy = ev => ((BatchTestIntegrationEvent)ev).Group!
        };
        var subscription = SubscriptionInfo.Batch(typeof(RecordingBatchHandler), options);
        var scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();

        for (var i = 0; i < 20; i++)
        {
            await dispatcher.EnqueueAsync(
                new BatchTestIntegrationEvent { Value = i, Group = $"g{i}" },
                subscription,
                typeof(BatchTestIntegrationEvent),
                scopeFactory);
        }

        handled.Should().HaveCount(20);
        dispatcher.BucketCount.Should().Be(0, "idle GroupBy buckets must be removed after flush");

        await dispatcher.DisposeAsync();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task EnqueueAsync_ShouldDetachCancellation_AfterFlushCompletes()
    {
        var handled = new List<IReadOnlyList<BatchTestIntegrationEvent>>();
        await using var provider = BuildProvider(handled);

        var dispatcher = new EventBatchDispatcher();
        var options = new IntegrationEventBatchOptions { MessageLimit = 1, TimeLimit = TimeSpan.FromMinutes(1) };
        var subscription = SubscriptionInfo.Batch(typeof(RecordingBatchHandler), options);
        using var cts = new CancellationTokenSource();

        var enqueue = dispatcher.EnqueueAsync(
            new BatchTestIntegrationEvent { Value = 1 },
            subscription,
            typeof(BatchTestIntegrationEvent),
            provider.GetRequiredService<IServiceScopeFactory>(),
            cts.Token);

        await enqueue.WaitAsync(TimeSpan.FromSeconds(2));
        cts.Cancel();

        enqueue.IsCompletedSuccessfully.Should().BeTrue();
        handled.Should().ContainSingle();

        await dispatcher.DisposeAsync();
    }

    private static ServiceProvider BuildProvider(List<IReadOnlyList<BatchTestIntegrationEvent>> handled)
    {
        var services = new ServiceCollection();
        services.AddSingleton<RecordingBatchHandler>(
            _ => new RecordingBatchHandler(batch => handled.Add(batch.ToList())));
        services.AddSingleton<IIntegrationEventBatchHandler<BatchTestIntegrationEvent>>(
            sp => sp.GetRequiredService<RecordingBatchHandler>());
        return services.BuildServiceProvider();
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

    private sealed class ThrowingBatchHandler : IIntegrationEventBatchHandler<BatchTestIntegrationEvent>
    {
        public Task Handle(IReadOnlyList<BatchTestIntegrationEvent> integrationEvents)
            => throw new InvalidOperationException("batch-handler-failed");
    }

    private sealed class BlockingBatchHandler : IIntegrationEventBatchHandler<BatchTestIntegrationEvent>
    {
        private readonly TaskCompletionSource _flushStarted;

        private readonly TaskCompletionSource _releaseFlush;

        private readonly List<IReadOnlyList<BatchTestIntegrationEvent>> _handled;

        public BlockingBatchHandler(
            TaskCompletionSource flushStarted,
            TaskCompletionSource releaseFlush,
            List<IReadOnlyList<BatchTestIntegrationEvent>> handled)
        {
            _flushStarted = flushStarted;
            _releaseFlush = releaseFlush;
            _handled = handled;
        }

        public async Task Handle(IReadOnlyList<BatchTestIntegrationEvent> integrationEvents)
        {
            _flushStarted.TrySetResult();
            await _releaseFlush.Task.ConfigureAwait(false);
            _handled.Add(integrationEvents.ToList());
        }
    }
}
