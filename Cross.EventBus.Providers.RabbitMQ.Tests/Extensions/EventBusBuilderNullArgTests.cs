namespace Cross.EventBus.Providers.RabbitMQ.Tests.Extensions;

[TestFixture]
public class EventBusBuilderNullArgTests
{
    [Test]
    [Category(TestCategory.UNIT)]
    public void UseRabbitMq_ShouldThrow_WhenBuilderNull()
    {
        IEventBusBuilder builder = null!;

        var act = () => builder.UseRabbitMq();

        act.Should().Throw<ArgumentNullException>();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void UseRabbitMq_ShouldThrow_WhenConfigureNull()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        IEventBusBuilder? captured = null;
        services.AddCrossEventBus(bus => captured = bus);

        var act = () => captured!.UseRabbitMq(null!);

        act.Should().Throw<ArgumentNullException>();
    }
}
