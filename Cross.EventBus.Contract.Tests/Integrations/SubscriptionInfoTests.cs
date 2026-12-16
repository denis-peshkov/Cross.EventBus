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
        subscription.IsBatch.Should().BeFalse();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void Batch_Should_Create_Batch_Subscription()
    {
        var handlerType = typeof(TestIntegrationEventHandler);
        var options = new IntegrationEventBatchOptions { MessageLimit = 4 };

        var subscription = SubscriptionInfo.Batch(handlerType, options);

        subscription.IsBatch.Should().BeTrue();
        subscription.IsDynamic.Should().BeFalse();
        subscription.HandlerType.Should().Be(handlerType);
        subscription.BatchOptions.Should().BeSameAs(options);
    }
}
