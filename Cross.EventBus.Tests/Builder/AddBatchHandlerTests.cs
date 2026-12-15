namespace Cross.EventBus.Tests.Builder;

[TestFixture]
public class AddBatchHandlerTests
{
    [Test]
    [Category(TestCategory.UNIT)]
    public async Task AddBatchHandler_ShouldRegisterHandlerAndSubscribeOnHostStart()
    {
        var transport = new Mock<IEventBusTransport>();
        IntegrationEventBatchOptions? capturedOptions = null;
        transport
            .Setup(
                x => x.SubscribeBatchAsync<BatchHandlerTestEvent, TestBatchHandler>(
                    It.IsAny<IntegrationEventBatchOptions>(),
                    It.IsAny<string?>()))
            .Callback<IntegrationEventBatchOptions, string?>((options, _) => capturedOptions = options)
            .Returns(Task.CompletedTask);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(transport.Object);
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        services.AddCrossEventBus(
            bus => bus.AddBatchHandler<BatchHandlerTestEvent, TestBatchHandler>(
                o =>
                {
                    o.MessageLimit = 5;
                    o.TimeLimit = TimeSpan.FromSeconds(2);
                }));

        await using var provider = services.BuildServiceProvider();
        var hosted = provider.GetServices<IHostedService>().OfType<EventBusSubscriptionHostedService>().Single();
        await hosted.StartAsync(CancellationToken.None);

        transport.Verify(
            x => x.SubscribeBatchAsync<BatchHandlerTestEvent, TestBatchHandler>(
                It.IsAny<IntegrationEventBatchOptions>(),
                null),
            Times.Once);
        capturedOptions.Should().NotBeNull();
        capturedOptions!.MessageLimit.Should().Be(5);
        capturedOptions.TimeLimit.Should().Be(TimeSpan.FromSeconds(2));
        provider.GetService<TestBatchHandler>().Should().NotBeNull();
        provider.GetService<IEventBatchDispatcher>().Should().NotBeNull();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task AddBatchHandler_WithGroupBy_ShouldSetGroupByOnOptions()
    {
        var transport = new Mock<IEventBusTransport>();
        IntegrationEventBatchOptions? capturedOptions = null;
        transport
            .Setup(
                x => x.SubscribeBatchAsync<BatchHandlerTestEvent, TestBatchHandler>(
                    It.IsAny<IntegrationEventBatchOptions>(),
                    "batch-endpoint"))
            .Callback<IntegrationEventBatchOptions, string?>((options, _) => capturedOptions = options)
            .Returns(Task.CompletedTask);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(transport.Object);
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        services.AddCrossEventBus(
            bus => bus.AddBatchHandler<BatchHandlerTestEvent, TestBatchHandler>(
                o => o.MessageLimit = 2,
                ev => ev.Id.ToString(),
                "batch-endpoint"));

        await using var provider = services.BuildServiceProvider();
        var hosted = provider.GetServices<IHostedService>().OfType<EventBusSubscriptionHostedService>().Single();
        await hosted.StartAsync(CancellationToken.None);

        capturedOptions.Should().NotBeNull();
        capturedOptions!.GroupBy.Should().NotBeNull();
        var sample = new BatchHandlerTestEvent();
        capturedOptions.GroupBy!(sample).Should().Be(sample.Id.ToString());
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void AddBatchHandler_ShouldThrow_WhenOptionsInvalid()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(new Mock<IEventBusTransport>().Object);
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());

        Action act = () => services.AddCrossEventBus(
            bus => bus.AddBatchHandler<BatchHandlerTestEvent, TestBatchHandler>(o => o.MessageLimit = 0));

        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("MessageLimit");
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void AddBatchHandler_WithGroupBy_ShouldThrow_WhenGroupByNull()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(new Mock<IEventBusTransport>().Object);
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());

        Action act = () => services.AddCrossEventBus(
            bus => bus.AddBatchHandler<BatchHandlerTestEvent, TestBatchHandler>(
                o => o.MessageLimit = 2,
                groupBy: null!));

        act.Should().Throw<ArgumentNullException>().WithParameterName("groupBy");
    }

    private sealed record BatchHandlerTestEvent : IntegrationEvent;

    private sealed class TestBatchHandler : IIntegrationEventBatchHandler<BatchHandlerTestEvent>
    {
        public Task Handle(IReadOnlyList<BatchHandlerTestEvent> integrationEvents) => Task.CompletedTask;
    }
}
