namespace Cross.EventBus.IntegrationEventLog.Tests.Services;

[TestFixture]
public class IntegrationEventLogServiceTests
{
    [Test]
    [Category(TestCategory.UNIT)]
    public void Constructor_ShouldThrow_WhenDbConnectionNull()
    {
        var act = () => new IntegrationEventLogService((DbConnection)null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task SaveEvent_ShouldThrow_WhenTransactionNull()
    {
        var connection = new Mock<DbConnection>();
        var service = new IntegrationEventLogService(connection.Object);

        Func<Task> act = () => service.SaveEvent(new TestLogIntegrationEvent(), null!);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("transaction");
    }
}
