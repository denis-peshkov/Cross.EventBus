namespace Cross.EventBus.Tests.Builder;

[TestFixture]
public class AddCrossEventBusTests
{
    [Test]
    [Category(TestCategory.UNIT)]
    public async Task AddHandler_ShouldRegisterHandlerAndSubscribeOnHostStart()
    {
        var eventBus = new Mock<IEventBus>(MockBehavior.Strict);
        eventBus
            .Setup(x => x.SubscribeAsync<TestQueueIntegrationEvent, TestQueueIntegrationEventHandler>(null))
            .Returns(Task.CompletedTask);

        var configuration = new ConfigurationBuilder().Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddSingleton(eventBus.Object);

        services.AddCrossEventBus(bus =>
            bus.AddHandler<TestQueueIntegrationEvent, TestQueueIntegrationEventHandler>());

        await using var provider = services.BuildServiceProvider();

        provider.GetService<TestQueueIntegrationEventHandler>().Should().NotBeNull();

        var registrations = provider.GetRequiredService<EventBusHandlerRegistrationCollection>();
        registrations.Registrations.Should().ContainSingle();
        registrations.Registrations[0].EventType.Should().Be(typeof(TestQueueIntegrationEvent));
        registrations.Registrations[0].HandlerType.Should().Be(typeof(TestQueueIntegrationEventHandler));

        var hostedServices = provider.GetServices<IHostedService>().ToList();
        hostedServices.Should().ContainSingle(s => s is EventBusSubscriptionHostedService);

        foreach (var hosted in hostedServices)
        {
            await hosted.StartAsync(CancellationToken.None);
        }

        eventBus.Verify(
            x => x.SubscribeAsync<TestQueueIntegrationEvent, TestQueueIntegrationEventHandler>(null),
            Times.Once);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task AddHandler_WithEndpointName_ShouldPassOverrideToSubscribe()
    {
        const string endpointName = "ordering.order-started";
        var eventBus = new Mock<IEventBus>(MockBehavior.Strict);
        eventBus
            .Setup(x => x.SubscribeAsync<TestQueueIntegrationEvent, TestQueueIntegrationEventHandler>(endpointName))
            .Returns(Task.CompletedTask);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(eventBus.Object);
        services.AddCrossEventBus(new ConfigurationBuilder().Build(), bus =>
            bus.AddHandler<TestQueueIntegrationEvent, TestQueueIntegrationEventHandler>(endpointName));

        await using var provider = services.BuildServiceProvider();
        foreach (var hosted in provider.GetServices<IHostedService>())
        {
            await hosted.StartAsync(CancellationToken.None);
        }

        eventBus.Verify(
            x => x.SubscribeAsync<TestQueueIntegrationEvent, TestQueueIntegrationEventHandler>(endpointName),
            Times.Once);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task AddCrossEventBus_WithoutHandlers_ShouldStartWithoutSubscriptions()
    {
        var eventBus = new Mock<IEventBus>(MockBehavior.Strict);
        var configuration = new ConfigurationBuilder().Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddSingleton(eventBus.Object);

        services.AddCrossEventBus(_ => { });

        await using var provider = services.BuildServiceProvider();
        var registrations = provider.GetRequiredService<EventBusHandlerRegistrationCollection>();
        registrations.Registrations.Should().BeEmpty();

        foreach (var hosted in provider.GetServices<IHostedService>())
        {
            await hosted.StartAsync(CancellationToken.None);
        }

        eventBus.VerifyNoOtherCalls();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void AddCrossEventBus_WithoutConfigurationInstance_ShouldThrow()
    {
        var services = new ServiceCollection();

        var act = () => services.AddCrossEventBus(_ => { });

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*IConfiguration*");
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task AddCrossEventBus_WithExplicitConfiguration_ShouldWorkWithoutSingleton()
    {
        var eventBus = new Mock<IEventBus>(MockBehavior.Strict);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(eventBus.Object);

        services.AddCrossEventBus(new ConfigurationBuilder().Build(), _ => { });

        await using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<EventBusHandlerRegistrationCollection>().Registrations.Should().BeEmpty();
    }

    private sealed class TestQueueIntegrationEventHandler : IIntegrationEventHandler<TestQueueIntegrationEvent>
    {
        public Task Handle(TestQueueIntegrationEvent ev) => Task.CompletedTask;
    }
}
