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
}
