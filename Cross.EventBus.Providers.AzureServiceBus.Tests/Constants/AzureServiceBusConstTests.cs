namespace Cross.EventBus.Providers.AzureServiceBus.Tests.Constants;

[TestFixture]
public class AzureServiceBusConstTests
{
    [Test]
    [Category(TestCategory.UNIT)]
    public void IntegrationEventSuffix_ShouldBeExpectedValue()
    {
        AzureServiceBusConst.INTEGRATION_EVENT_SUFFIX.Should().Be("IntegrationEvent");
    }
}
