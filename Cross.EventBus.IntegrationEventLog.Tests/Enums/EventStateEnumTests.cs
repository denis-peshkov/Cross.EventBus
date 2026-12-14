namespace Cross.EventBus.IntegrationEventLog.Tests.Enums;

[TestFixture]
public class EventStateEnumTests
{
    [Test]
    [Category(TestCategory.UNIT)]
    public void Values_ShouldMatchExpectedNumericCodes()
    {
        ((int)EventStateEnum.NotPublished).Should().Be(1);
        ((int)EventStateEnum.InProgress).Should().Be(2);
        ((int)EventStateEnum.Published).Should().Be(3);
        ((int)EventStateEnum.PublishingFailed).Should().Be(4);
    }
}
