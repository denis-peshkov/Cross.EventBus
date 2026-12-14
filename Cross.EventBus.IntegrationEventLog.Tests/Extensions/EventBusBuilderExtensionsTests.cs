namespace Cross.EventBus.IntegrationEventLog.Tests.Extensions;

[TestFixture]
public class EventBusBuilderExtensionsTests
{
    [Test]
    [Category(TestCategory.UNIT)]
    public void UseOutbox_ShouldThrow_WhenBuilderNull()
    {
        IEventBusBuilder builder = null!;

        var act = () => builder.UseOutbox<IntegrationEventLogContext>();

        act.Should().Throw<ArgumentNullException>();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void UseOutbox_ShouldRegisterOutboxServices()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().Build();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddSingleton(Mock.Of<IEventBusTransport>());
        services.AddDbContext<IntegrationEventLogContext>(o =>
            o.UseInMemoryDatabase(Guid.NewGuid().ToString())
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));

        services.AddCrossEventBus(bus => bus.UseOutbox<IntegrationEventLogContext>());

        // Public SUT ctor calls GetDbConnection(); assert registration only under InMemory.
        services.Should().Contain(d => d.ServiceType == typeof(IEventBusWithIntegrationEventLogService));
        services.Should().Contain(d => d.ServiceType == typeof(Func<DbConnection, IIntegrationEventLogService>));
    }

#pragma warning disable CS0618
    [Test]
    [Category(TestCategory.UNIT)]
    public void AddEventBusWithIntegrationEventLogModule_ShouldRegisterServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<IntegrationEventLogContext>(o =>
            o.UseInMemoryDatabase(Guid.NewGuid().ToString()));

        services.AddEventBusWithIntegrationEventLogModule<IntegrationEventLogContext>();

        services.Should().Contain(d => d.ServiceType == typeof(IEventBusWithIntegrationEventLogService));
    }
#pragma warning restore CS0618
}
