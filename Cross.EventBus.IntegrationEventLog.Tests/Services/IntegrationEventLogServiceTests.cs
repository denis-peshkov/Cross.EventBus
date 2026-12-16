namespace Cross.EventBus.IntegrationEventLog.Tests.Services;

[TestFixture]
public class IntegrationEventLogServiceTests
{
    private static DbContextOptions<IntegrationEventLogContext> CreateInMemoryOptions()
        => new DbContextOptionsBuilder<IntegrationEventLogContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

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

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task EnsureEventLogEntryAsync_ShouldInsertOnce_WhenCalledTwiceWithSameEventId()
    {
        var options = CreateInMemoryOptions();
        await using var context = new IntegrationEventLogContext(options);
        var service = new IntegrationEventLogService(context);
        var integrationEvent = new TestLogIntegrationEvent();
        var transactionId = Guid.NewGuid();

        await service.EnsureEventLogEntryAsync(integrationEvent, transactionId);
        await service.EnsureEventLogEntryAsync(integrationEvent, Guid.NewGuid());

        (await context.IntegrationEventLog.CountAsync()).Should().Be(1);
        var stored = await context.IntegrationEventLog.SingleAsync();
        stored.Id.Should().Be(integrationEvent.Id);
        stored.TransactionId.Should().Be(transactionId.ToString());
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task EnsureEventLogEntryAsync_ShouldInsert_WhenTrackerHadStaleAddedEntry()
    {
        var options = CreateInMemoryOptions();
        await using var context = new IntegrationEventLogContext(options);
        var service = new IntegrationEventLogService(context);
        var integrationEvent = new TestLogIntegrationEvent();
        var transactionId = Guid.NewGuid();

        // Simulate previous failed attempt: tracker still holds Added, store has nothing.
        context.IntegrationEventLog.Add(new IntegrationEventLogEntryEntity(integrationEvent, Guid.NewGuid()));

        await service.EnsureEventLogEntryAsync(integrationEvent, transactionId);

        (await context.IntegrationEventLog.CountAsync()).Should().Be(1);
        (await context.IntegrationEventLog.SingleAsync()).TransactionId.Should().Be(transactionId.ToString());
    }
}
