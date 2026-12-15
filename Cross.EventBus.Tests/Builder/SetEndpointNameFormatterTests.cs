namespace Cross.EventBus.Tests.Builder;

[TestFixture]
public class SetEndpointNameFormatterTests
{
    [Test]
    [Category(TestCategory.UNIT)]
    public void SetEndpointNameFormatter_ShouldReplaceDefault()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Mock.Of<IEventBus>());

        services.AddCrossEventBus(new ConfigurationBuilder().Build(), bus =>
            bus.SetEndpointNameFormatter(new KebabCaseEndpointNameFormatter(prefix: "ordering")));

        using var provider = services.BuildServiceProvider();
        var formatter = provider.GetRequiredService<IEndpointNameFormatter>();

        formatter.Should().BeOfType<KebabCaseEndpointNameFormatter>();
        formatter.Format("OrderStartedIntegrationEvent", "orders")
            .Should().Be("ordering.order-started-integration-event.orders");
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void AddCrossEventBus_ShouldRegisterDefaultFormatter()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Mock.Of<IEventBus>());
        services.AddCrossEventBus(new ConfigurationBuilder().Build(), _ => { });

        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<IEndpointNameFormatter>()
            .Should().BeOfType<DefaultEndpointNameFormatter>();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void SetEndpointNameFormatter_ShouldThrow_WhenNull()
    {
        IEventBusBuilder? captured = null;
        var services = new ServiceCollection();
        services.AddCrossEventBus(new ConfigurationBuilder().Build(), bus => captured = bus);

        var act = () => captured!.SetEndpointNameFormatter(null!);

        act.Should().Throw<ArgumentNullException>();
    }
}
