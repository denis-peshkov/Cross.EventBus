namespace Cross.EventBus.IntegrationEventLog.Tests.Utilities;

[TestFixture]
public class ResilientTransactionTests
{
    private static DbContextOptions<IntegrationEventLogContext> CreateInMemoryOptions()
        => new DbContextOptionsBuilder<IntegrationEventLogContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task ExecuteAsync_ShouldCommitAction_InMemoryDatabase()
    {
        var options = CreateInMemoryOptions();

        await using var context = new IntegrationEventLogContext(options);
        var executed = false;

        await ResilientTransaction.New(context).ExecuteAsync(async () =>
        {
            executed = true;
            await Task.CompletedTask;
        });

        executed.Should().BeTrue();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task ExecuteAsync_ShouldPersistEntity_WhenActionAddsEntry()
    {
        var options = CreateInMemoryOptions();

        await using var context = new IntegrationEventLogContext(options);
        var integrationEvent = new TestLogIntegrationEvent();
        var transactionId = Guid.NewGuid();

        await ResilientTransaction.New(context).ExecuteAsync(async () =>
        {
            context.IntegrationEventLog.Add(new IntegrationEventLogEntryEntity(integrationEvent, transactionId));
            await context.SaveChangesAsync();
        });

        context.IntegrationEventLog.Count().Should().Be(1);
        context.IntegrationEventLog.Single().Id.Should().Be(integrationEvent.Id);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task RehydrateChangeTrackerAfterRollbackAsync_ShouldMarkUnchangedAsAdded_WhenRowMissing()
    {
        var options = CreateInMemoryOptions();

        await using var context = new IntegrationEventLogContext(options);
        var integrationEvent = new TestLogIntegrationEvent();
        var entry = new IntegrationEventLogEntryEntity(integrationEvent, Guid.NewGuid());

        // Simulate SaveChanges + rollback: tracker Unchanged, store never committed the row.
        context.IntegrationEventLog.Add(entry);
        context.Entry(entry).State = EntityState.Unchanged;

        await ResilientTransaction.RehydrateChangeTrackerAfterRollbackAsync(context);

        context.Entry(entry).State.Should().Be(EntityState.Added);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task RehydrateChangeTrackerAfterRollbackAsync_ShouldMarkUnchangedAsModified_WhenStoreDiffers()
    {
        var options = CreateInMemoryOptions();

        await using var context = new IntegrationEventLogContext(options);
        var integrationEvent = new TestLogIntegrationEvent();
        var entry = new IntegrationEventLogEntryEntity(integrationEvent, Guid.NewGuid());

        context.IntegrationEventLog.Add(entry);
        await context.SaveChangesAsync();

        // Simulate SaveChanges of an update + rollback: tracker holds new values as Unchanged,
        // store still has the previous committed row.
        entry.State = EventStateEnum.Published;
        context.Entry(entry).State = EntityState.Detached;
        context.Attach(entry);

        await ResilientTransaction.RehydrateChangeTrackerAfterRollbackAsync(context);

        context.Entry(entry).State.Should().Be(EntityState.Modified);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task RehydrateChangeTrackerAfterRollbackAsync_ShouldLeaveUnchanged_WhenStoreMatches()
    {
        var options = CreateInMemoryOptions();

        await using var context = new IntegrationEventLogContext(options);
        var integrationEvent = new TestLogIntegrationEvent();
        var entry = new IntegrationEventLogEntryEntity(integrationEvent, Guid.NewGuid());

        context.IntegrationEventLog.Add(entry);
        await context.SaveChangesAsync();

        context.Entry(entry).State.Should().Be(EntityState.Unchanged);

        await ResilientTransaction.RehydrateChangeTrackerAfterRollbackAsync(context);

        context.Entry(entry).State.Should().Be(EntityState.Unchanged);
    }
}
