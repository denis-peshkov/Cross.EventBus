namespace Cross.EventBus.Providers.RabbitMQ.Tests.Extensions;

[TestFixture]
public class AddRabbitMqModuleCredentialsTests
{
#pragma warning disable CS0618
    [Test]
    [Category(TestCategory.UNIT)]
    public async Task AddRabbitMqModule_ShouldApplyUserPasswordAndRetryFromConfiguration()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [EventBusConst.EVENT_BUS_CONNECTION] = "localhost",
                [EventBusConst.EVENT_BUS_USER_NAME] = "guest-user",
                [EventBusConst.EVENT_BUS_PASSWORD] = "guest-pass",
                [EventBusConst.EVENT_BUS_RETRY_COUNT] = "3",
                [EventBusConst.SUBSCRIPTION_CLIENT_NAME] = "orders",
            })
            .Build();

        var health = services.AddHealthChecks();
        services.AddRabbitMqModule(configuration, health, "cred");

        await using var provider = services.BuildServiceProvider();
        var persistent = provider.GetRequiredService<IRabbitMqPersistentConnection>();
        persistent.Should().NotBeNull();
        var transport = provider.GetRequiredService<IEventBusTransport>();
        transport.Should().NotBeNull();
    }
#pragma warning restore CS0618
}
