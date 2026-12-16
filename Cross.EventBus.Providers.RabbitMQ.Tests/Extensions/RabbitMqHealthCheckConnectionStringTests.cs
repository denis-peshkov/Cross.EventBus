namespace Cross.EventBus.Providers.RabbitMQ.Tests.Extensions;

[TestFixture]
public class RabbitMqHealthCheckConnectionStringTests
{
    [Test]
    [Category(TestCategory.UNIT)]
    public void BuildHealthCheckConnectionString_WithoutUser_ShouldUseHostOnly()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [EventBusConst.EVENT_BUS_CONNECTION] = "rabbit.local",
            })
            .Build();

        Cross.EventBus.Providers.RabbitMQ.Extensions.ServiceCollectionExtensions
            .BuildHealthCheckConnectionString(configuration)
            .Should()
            .Be("amqp://rabbit.local");
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void BuildHealthCheckConnectionString_WithUserAndPassword_ShouldIncludeEscapedCredentials()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [EventBusConst.EVENT_BUS_CONNECTION] = "rabbit.local",
                [EventBusConst.EVENT_BUS_USER_NAME] = "app/user",
                [EventBusConst.EVENT_BUS_PASSWORD] = "p@ss:word",
            })
            .Build();

        Cross.EventBus.Providers.RabbitMQ.Extensions.ServiceCollectionExtensions
            .BuildHealthCheckConnectionString(configuration)
            .Should()
            .Be("amqp://app%2Fuser:p%40ss%3Aword@rabbit.local");
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void BuildHealthCheckConnectionString_WithUserOnly_ShouldOmitPasswordSegment()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [EventBusConst.EVENT_BUS_CONNECTION] = "rabbit.local",
                [EventBusConst.EVENT_BUS_USER_NAME] = "bus-user",
            })
            .Build();

        Cross.EventBus.Providers.RabbitMQ.Extensions.ServiceCollectionExtensions
            .BuildHealthCheckConnectionString(configuration)
            .Should()
            .Be("amqp://bus-user@rabbit.local");
    }
}
