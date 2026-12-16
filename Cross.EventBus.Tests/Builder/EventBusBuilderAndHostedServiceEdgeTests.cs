namespace Cross.EventBus.Tests.Builder;

[TestFixture]
public class EventBusBuilderAndHostedServiceEdgeTests
{
    [Test]
    [Category(TestCategory.UNIT)]
    public async Task SubscriptionHostedService_StopAsync_ShouldComplete()
    {
        var eventBus = new Mock<IEventBus>(MockBehavior.Strict);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(eventBus.Object);
        services.AddCrossEventBus(new ConfigurationBuilder().Build(), _ => { });

        await using var provider = services.BuildServiceProvider();
        var hosted = provider.GetServices<IHostedService>().OfType<EventBusSubscriptionHostedService>().Single();

        await hosted.StopAsync(CancellationToken.None);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void AddCrossEventBus_ShouldThrow_WhenConfigurationArgumentNull()
    {
        var services = new ServiceCollection();

        var act = () => services.AddCrossEventBus((IConfiguration)null!, _ => { });

        act.Should().Throw<ArgumentNullException>();
    }
}
