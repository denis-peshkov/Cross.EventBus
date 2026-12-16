namespace Cross.EventBus.Tests.Services;

[TestFixture]
public class EventBusServiceNullCtorTests
{
    [Test]
    [Category(TestCategory.UNIT)]
    public void Constructor_ShouldThrow_WhenLoggerFactoryNull()
    {
        var act = () => new EventBusService(Mock.Of<IEventBusTransport>(), null!, Mock.Of<IServiceProvider>());

        act.Should().Throw<ArgumentNullException>();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void Constructor_ShouldThrow_WhenTransportNull()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        using var provider = services.BuildServiceProvider();

        var act = () => new EventBusService(null!, provider.GetRequiredService<ILoggerFactory>(), provider);

        act.Should().Throw<ArgumentNullException>();
    }
}
