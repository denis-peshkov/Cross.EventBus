namespace Cross.EventBus.Providers.AzureServiceBus.Tests.Extensions;

[TestFixture]
public class EventBusBuilderExtensionsTests
{
    private const string FakeConnectionString =
        "Endpoint=sb://example.servicebus.windows.net/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=fakeKey1234567890=";

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task UseAzureServiceBus_WithHealthChecksDisabled_ShouldNotRegisterHealthCheck()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [EventBusConst.EVENT_BUS_CONNECTION] = FakeConnectionString,
                [EventBusConst.SUBSCRIPTION_CLIENT_NAME] = "test-subscription",
            })
            .Build();
        services.AddSingleton<IConfiguration>(configuration);

        services.AddCrossEventBus(bus =>
        {
            bus.UseAzureServiceBus(o => o.Enabled = false);
        });

        await using var provider = services.BuildServiceProvider();
        provider.GetService<IEventBus>().Should().NotBeNull();
        provider.GetService<HealthCheckService>().Should().BeNull();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task UseAzureServiceBus_WithHealthChecksEnabled_ShouldRegisterHealthCheckService()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [EventBusConst.EVENT_BUS_CONNECTION] = FakeConnectionString,
                [EventBusConst.SUBSCRIPTION_CLIENT_NAME] = "test-subscription",
            })
            .Build();
        services.AddSingleton<IConfiguration>(configuration);

        services.AddCrossEventBus(bus =>
        {
            bus.UseAzureServiceBus();
        });

        await using var provider = services.BuildServiceProvider();
        provider.GetService<IEventBus>().Should().NotBeNull();
        provider.GetService<HealthCheckService>().Should().NotBeNull();

        var options = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<HealthCheckServiceOptions>>();
        options.Value.Registrations.Select(r => r.Name).Should().Contain("eventbus-azureservicebus-check");
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task UseAzureServiceBus_WithCustomName_ShouldRegisterNamedHealthCheck()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [EventBusConst.EVENT_BUS_CONNECTION] = FakeConnectionString,
                [EventBusConst.SUBSCRIPTION_CLIENT_NAME] = "test-subscription",
            })
            .Build();
        services.AddSingleton<IConfiguration>(configuration);

        services.AddCrossEventBus(bus =>
        {
            bus.UseAzureServiceBus(o => o.Name = "ordering");
        });

        await using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<HealthCheckServiceOptions>>();
        options.Value.Registrations.Select(r => r.Name).Should().Contain("ordering-azureservicebus-check");
    }
}

