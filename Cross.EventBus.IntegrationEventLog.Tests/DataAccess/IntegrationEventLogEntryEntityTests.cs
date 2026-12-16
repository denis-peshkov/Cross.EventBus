namespace Cross.EventBus.IntegrationEventLog.Tests.DataAccess;

[TestFixture]
public class IntegrationEventLogEntryEntityTests
{
    [Test]
    [Category(TestCategory.UNIT)]
    public void Constructor_ShouldInitializeEntityFromEvent()
    {
        var integrationEvent = new TestLogIntegrationEvent();
        var transactionId = Guid.NewGuid();

        var entry = new IntegrationEventLogEntryEntity(integrationEvent, transactionId);

        entry.Id.Should().Be(integrationEvent.Id);
        entry.CreatedAt.Should().Be(integrationEvent.CreatedAt);
        entry.EventTypeName.Should().Be(typeof(TestLogIntegrationEvent).FullName);
        entry.TransactionId.Should().Be(transactionId.ToString());
        entry.State.Should().Be(EventStateEnum.NotPublished);
        entry.TimesSent.Should().Be(0);
        entry.EventTypeShortName.Should().Be(nameof(TestLogIntegrationEvent));
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void DeserializeJsonContent_ShouldRestoreIntegrationEvent()
    {
        var integrationEvent = new TestLogIntegrationEvent();
        var entry = new IntegrationEventLogEntryEntity(integrationEvent, Guid.NewGuid());

        entry.DeserializeJsonContent(typeof(TestLogIntegrationEvent));

        entry.IntegrationEvent.Should().NotBeNull();
        entry.IntegrationEvent.Should().BeOfType<TestLogIntegrationEvent>();
        entry.IntegrationEvent!.Id.Should().Be(integrationEvent.Id);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void PrivateParameterlessConstructor_ShouldCreateInstance()
    {
        var ctor = typeof(IntegrationEventLogEntryEntity).GetConstructor(
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
            binder: null,
            types: Type.EmptyTypes,
            modifiers: null);

        ctor.Should().NotBeNull();
        var entry = (IntegrationEventLogEntryEntity)ctor!.Invoke(null);

        entry.Should().NotBeNull();
        entry.EventTypeShortName.Should().BeNull();
    }
}
