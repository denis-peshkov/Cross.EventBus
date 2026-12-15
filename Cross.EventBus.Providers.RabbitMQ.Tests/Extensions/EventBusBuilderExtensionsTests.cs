namespace Cross.EventBus.Providers.RabbitMQ.Tests.Extensions;

[TestFixture]
public class EventBusBuilderExtensionsTests
{
    [Test]
    [Category(TestCategory.UNIT)]
    public async Task UseRabbitMq_WithHealthChecksDisabled_ShouldNotRegisterHealthCheck()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [EventBusConst.EVENT_BUS_CONNECTION] = "localhost",
                [EventBusConst.SUBSCRIPTION_CLIENT_NAME] = "test-subscription",
            })
            .Build();
        services.AddSingleton<IConfiguration>(configuration);

        services.AddCrossEventBus(bus =>
        {
            bus.UseRabbitMq(o => o.Enabled = false);
        });

        await using var provider = services.BuildServiceProvider();
        provider.GetService<IEventBus>().Should().NotBeNull();
        provider.GetService<HealthCheckService>().Should().BeNull();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task UseRabbitMq_WithCustomName_ShouldRegisterNamedHealthCheckDescriptor()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [EventBusConst.EVENT_BUS_CONNECTION] = "localhost",
                [EventBusConst.SUBSCRIPTION_CLIENT_NAME] = "test-subscription",
            })
            .Build();
        services.AddSingleton<IConfiguration>(configuration);

        services.AddCrossEventBus(bus =>
        {
            bus.UseRabbitMq(o => o.Name = "ordering");
        });

        var descriptor = services.FirstOrDefault(d =>
            d.ServiceType.FullName == "Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckService");
        descriptor.Should().NotBeNull();

        await using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<HealthCheckServiceOptions>>();
        options.Value.Registrations.Select(r => r.Name).Should().Contain("ordering-rabbitmqbus-check");
    }
}
