namespace Cross.EventBus.Providers.AzureServiceBus.Tests.Services;

[TestFixture]
public class AzureServiceBusPersistentConnectionTests
{
    private const string FakeConnectionString =
        "Endpoint=sb://example.servicebus.windows.net/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=fakeKey1234567890abcdefghij=";

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task TopicClient_AndAdministrationClient_ShouldBeAvailable()
    {
        await using var connection = new AzureServiceBusPersistentConnection(FakeConnectionString);

        connection.TopicClient.Should().NotBeNull();
        connection.AdministrationClient.Should().NotBeNull();
        connection.CreateModel().Should().BeSameAs(connection.TopicClient);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task DisposeAsync_ShouldBeIdempotent()
    {
        var connection = new AzureServiceBusPersistentConnection(FakeConnectionString);

        await connection.DisposeAsync();
        await connection.DisposeAsync();
    }
}
