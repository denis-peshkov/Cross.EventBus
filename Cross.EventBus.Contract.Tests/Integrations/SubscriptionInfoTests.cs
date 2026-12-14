namespace Cross.EventBus.Contract.Tests.Integrations;

[TestFixture]
public class SubscriptionInfoTests
{
    [Test]
    [Category(TestCategory.UNIT)]
    public void Typed_Should_Create_Non_Dynamic_Subscription()
    {
        var handlerType = typeof(TestIntegrationEventHandler);

        var subscription = SubscriptionInfo.Typed(handlerType);

        subscription.IsDynamic.Should().BeFalse();
        subscription.HandlerType.Should().Be(handlerType);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void Dynamic_Should_Create_Dynamic_Subscription()
    {
        var handlerType = typeof(TestDynamicIntegrationEventHandler);

        var subscription = SubscriptionInfo.Dynamic(handlerType);

        subscription.IsDynamic.Should().BeTrue();
        subscription.HandlerType.Should().Be(handlerType);
    }
}
