namespace Cross.EventBus.Contract.Tests.Formatters;

[TestFixture]
public class EndpointNameFormatterTests
{
    [Test]
    [Category(TestCategory.UNIT)]
    public void Default_ShouldUseEventDotSubscription()
    {
        DefaultEndpointNameFormatter.Instance
            .Format("OrderStartedIntegrationEvent", "orders")
            .Should().Be("OrderStartedIntegrationEvent.orders");
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void Default_ShouldUseEventOnly_WhenSubscriptionMissing()
    {
        DefaultEndpointNameFormatter.Instance
            .Format("OrderStartedIntegrationEvent", null)
            .Should().Be("OrderStartedIntegrationEvent");
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void KebabCase_ShouldJoinEventAndClient()
    {
        new KebabCaseEndpointNameFormatter()
            .Format("OrderStartedIntegrationEvent", "OrderingApi")
            .Should().Be("order-started-integration-event.ordering-api");
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void KebabCase_ShouldFormatWithPrefixAndCustomSeparator()
    {
        new KebabCaseEndpointNameFormatter(prefix: "ordering", separator: "__")
            .Format("OrderStartedIntegrationEvent", "orders")
            .Should().Be("ordering__order-started-integration-event__orders");
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void KebabCase_ShouldFormatWithPrefixAndSuffix_WhenClientMissing()
    {
        new KebabCaseEndpointNameFormatter(prefix: "ordering", suffix: "dev")
            .Format("OrderStartedIntegrationEvent", null)
            .Should().Be("ordering.order-started-integration-event.dev");
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void PascalCase_ShouldJoinEventAndClient()
    {
        new PascalCaseEndpointNameFormatter()
            .Format("OrderStartedIntegrationEvent", "OrderingApi")
            .Should().Be("OrderStartedIntegrationEvent.OrderingApi");
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void PascalCase_ShouldNormalizeKebabInputs()
    {
        new PascalCaseEndpointNameFormatter()
            .Format("order-started", "ordering-api")
            .Should().Be("OrderStarted.OrderingApi");
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void PascalCase_ShouldFormatWithPrefixSuffixAndSeparator()
    {
        new PascalCaseEndpointNameFormatter(prefix: "ctx", suffix: "dev", separator: "_")
            .Format("OrderStarted", "orders")
            .Should().Be("Ctx_OrderStarted_Orders_Dev");
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void KebabCase_ShouldReplaceUnderscoreDotAndSpaceWithHyphen()
    {
        // Current formatter emits a hyphen per separator char (no collapse of runs).
        new KebabCaseEndpointNameFormatter()
            .Format("Order_Started.Event Name", "api")
            .Should().Be("order--started--event--name.api");
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void KebabCase_ShouldReturnEmpty_WhenValueEmpty()
    {
        new KebabCaseEndpointNameFormatter()
            .Format(string.Empty, null)
            .Should().BeEmpty();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void KebabCase_ShouldUseDefaultSeparator_WhenSeparatorEmpty()
    {
        new KebabCaseEndpointNameFormatter(separator: string.Empty)
            .Format("OrderStarted", "orders")
            .Should().Be("order-started.orders");
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void PascalCase_ShouldReturnEmpty_WhenValueWhitespace()
    {
        new PascalCaseEndpointNameFormatter()
            .Format("   ", null)
            .Should().BeEmpty();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void PascalCase_ShouldKeepSingleCharParts()
    {
        new PascalCaseEndpointNameFormatter()
            .Format("a-b", null)
            .Should().Be("AB");
    }
}
