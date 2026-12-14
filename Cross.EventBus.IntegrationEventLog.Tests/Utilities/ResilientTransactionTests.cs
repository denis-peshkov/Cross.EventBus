namespace Cross.EventBus.IntegrationEventLog.Tests.Utilities;

[TestFixture]
public class ResilientTransactionTests
{
    private static DbContextOptions<IntegrationEventLogContext> CreateInMemoryOptions()
        => new DbContextOptionsBuilder<IntegrationEventLogContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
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
}
