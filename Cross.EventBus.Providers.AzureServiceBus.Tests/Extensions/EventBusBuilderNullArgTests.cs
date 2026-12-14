namespace Cross.EventBus.Providers.AzureServiceBus.Tests.Extensions;

[TestFixture]
public class EventBusBuilderNullArgTests
{
    [Test]
    [Category(TestCategory.UNIT)]
    public void UseAzureServiceBus_ShouldThrow_WhenBuilderNull()
    {
        IEventBusBuilder builder = null!;

        var act = () => builder.UseAzureServiceBus();

        act.Should().Throw<ArgumentNullException>();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void UseAzureServiceBus_ShouldThrow_WhenConfigureNull()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        IEventBusBuilder? captured = null;
        services.AddCrossEventBus(bus => captured = bus);

        var act = () => captured!.UseAzureServiceBus(null!);

        act.Should().Throw<ArgumentNullException>();
    }
}
