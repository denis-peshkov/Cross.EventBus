namespace Cross.EventBus.Contract.Tests.Integrations;

[TestFixture]
public class IntegrationEventTests
{
    [Test]
    [Category(TestCategory.UNIT)]
    public void Default_Constructor_Sets_Id_And_CreatedAt()
    {
        var before = DateTime.UtcNow;
        var integrationEvent = new IntegrationEvent();
        var after = DateTime.UtcNow;

        integrationEvent.Id.Should().NotBe(Guid.Empty);
        integrationEvent.CreatedAt.Should().BeOnOrAfter(before).And.BeOnOrBefore(after);
        integrationEvent.Metadata.Should().NotBeNull().And.BeEmpty();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void Parameterized_Constructor_Sets_Provided_Values()
    {
        var id = Guid.NewGuid();
        var createdAt = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc);

        var integrationEvent = new IntegrationEvent(id, createdAt);

        integrationEvent.Id.Should().Be(id);
        integrationEvent.CreatedAt.Should().Be(createdAt);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void Serialize_And_Deserialize_Preserves_Properties()
    {
        var id = Guid.NewGuid();
        var createdAt = new DateTime(2021, 6, 15, 12, 0, 0, DateTimeKind.Utc);
        var source = new IntegrationEvent(id, createdAt);
        source.Metadata["key"] = "value";

        var json = JsonSerializer.Serialize(source);
        var restored = JsonSerializer.Deserialize<IntegrationEvent>(json);

        restored.Should().NotBeNull();
        restored!.Id.Should().Be(id);
        restored.CreatedAt.Should().Be(createdAt);
        restored.Metadata.Should().ContainKey("key").WhoseValue.Should().Be("value");
    }
}
