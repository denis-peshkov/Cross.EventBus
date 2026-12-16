namespace Cross.EventBus.IntegrationEventLog.Tests.Services;

[TestFixture]
public class IntegrationEventTypeResolverTests
{
    [Test]
    [Category(TestCategory.UNIT)]
    public void Resolve_ShouldFindType_ByFullName_WhenNameHasNoIntegrationEventSuffix()
    {
        var fullName = typeof(OrderStarted).FullName;

        var resolved = IntegrationEventTypeResolver.Resolve(fullName, nameof(OrderStarted));

        resolved.Should().Be(typeof(OrderStarted));
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void Resolve_ShouldFindType_ByShortName_WhenNameHasNoIntegrationEventSuffix()
    {
        var resolved = IntegrationEventTypeResolver.Resolve(
            "Cross.EventBus.IntegrationEventLog.Tests.Events.Missing.OrderStarted",
            nameof(OrderStarted));

        resolved.Should().Be(typeof(OrderStarted));
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void Resolve_ShouldFindType_WhenNameEndsWithIntegrationEvent()
    {
        var fullName = typeof(TestLogIntegrationEvent).FullName;

        var resolved = IntegrationEventTypeResolver.Resolve(fullName, nameof(TestLogIntegrationEvent));

        resolved.Should().Be(typeof(TestLogIntegrationEvent));
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void Resolve_ShouldReturnNull_WhenTypeUnknown()
    {
        var resolved = IntegrationEventTypeResolver.Resolve(
            "Some.Namespace.CompletelyUnknownEvent",
            "CompletelyUnknownEvent");

        resolved.Should().BeNull();
    }
}
