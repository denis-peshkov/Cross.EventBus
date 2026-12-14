namespace Cross.EventBus.Tests.Extensions;

[TestFixture]
public class ServiceCollectionExtensionsObsoleteTests
{
    [Test]
    [Category(TestCategory.UNIT)]
    public void AddCrossEventBus_ShouldThrow_WhenServicesNull()
    {
        IServiceCollection services = null!;

        var act = () => services.AddCrossEventBus(_ => { });

        act.Should().Throw<ArgumentNullException>();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void AddCrossEventBus_ShouldThrow_WhenConfigureNull()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().Build();

        var act = () => services.AddCrossEventBus(configuration, null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void AddCrossEventBus_ShouldThrow_WhenConfigurationNull()
    {
        var services = new ServiceCollection();

        var act = () => services.AddCrossEventBus((IConfiguration)null!, _ => { });

        act.Should().Throw<ArgumentNullException>();
    }

#pragma warning disable CS0618
    [Test]
    [Category(TestCategory.UNIT)]
    public void AddQueue_ShouldReturnSameBuilder()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddSingleton(Mock.Of<IEventBus>());

        IEventBusBuilder? captured = null;
        services.AddCrossEventBus(bus => captured = bus);

        var result = captured!.AddQueue();

        result.Should().BeSameAs(captured);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void AddQueue_ShouldThrow_WhenBuilderNull()
    {
        IEventBusBuilder builder = null!;

        var act = () => builder.AddQueue();

        act.Should().Throw<ArgumentNullException>();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void AddQueueModule_ShouldRegisterFacade()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        services.AddQueueModule();

        services.Should().Contain(d => d.ServiceType == typeof(IEventBus));
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void AddQueueModule_ShouldThrow_WhenServicesNull()
    {
        IServiceCollection services = null!;

        var act = () => services.AddQueueModule();

        act.Should().Throw<ArgumentNullException>();
    }
#pragma warning restore CS0618
}
