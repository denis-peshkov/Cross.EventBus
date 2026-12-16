namespace Cross.EventBus.Providers.AzureServiceBus.Tests.Extensions;

[TestFixture]
public class ServiceCollectionExtensionsTests
{
    private const string FakeConnectionString =
        "Endpoint=sb://example.servicebus.windows.net/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=fakeKey1234567890=";

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task AddAzureServiceBusModule_ShouldRegisterEventBusServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    [EventBusConst.EVENT_BUS_CONNECTION] = FakeConnectionString,
                    [EventBusConst.SUBSCRIPTION_CLIENT_NAME] = "test-subscription",
                })
            .Build();

        var healthChecksBuilder = services.AddHealthChecks();
        services.AddAzureServiceBusModule(configuration, healthChecksBuilder, "eventbus");

        await using var provider = services.BuildServiceProvider();
        provider.GetService<IEventBusTransport>().Should().NotBeNull();
        provider.GetService<IEventBus>().Should().BeNull();
        provider.GetService<IAzureServiceBusPersistentConnection>().Should().NotBeNull();
        provider.GetService<IAzureServiceBusBroker>().Should().NotBeNull();
        provider.GetService<IEventBusSubscriptionsManager>().Should().NotBeNull();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task AddAzureServiceBusModule_ShouldRegisterHealthCheck()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    [EventBusConst.EVENT_BUS_CONNECTION] = FakeConnectionString,
                    [EventBusConst.SUBSCRIPTION_CLIENT_NAME] = "test-subscription",
                })
            .Build();

        var healthChecksBuilder = services.AddHealthChecks();
        services.AddAzureServiceBusModule(configuration, healthChecksBuilder, "eventbus");

        await using var provider = services.BuildServiceProvider();
        var healthCheckService = provider.GetRequiredService<HealthCheckService>();
        healthCheckService.Should().NotBeNull();
    }
}
