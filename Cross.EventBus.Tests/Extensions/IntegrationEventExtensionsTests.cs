namespace Cross.EventBus.Tests.Extensions;

[TestFixture]
public class IntegrationEventExtensionsTests
{
    [Test]
    [Category(TestCategory.UNIT)]
    public void WithHeadersContextMetadata_ShouldReturnSameEvent_WhenCorrelationIdIsEmpty()
    {
        var integrationEvent = new TestQueueIntegrationEvent();
        var headers = new Mock<IHeadersContextAccessor>();
        headers.Setup(x => x.CorrelationId).Returns(Guid.Empty);

        var result = integrationEvent.WithHeadersContextMetadata(headers.Object);

        result.Should().BeSameAs(integrationEvent);
        integrationEvent.Metadata.Should().BeEmpty();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void WithHeadersContextMetadata_ShouldPopulateMetadata_WhenCorrelationIdIsSet()
    {
        var integrationEvent = new TestQueueIntegrationEvent();
        var correlationId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var headers = new Mock<IHeadersContextAccessor>();
        headers.Setup(x => x.CorrelationId).Returns(correlationId);
        headers.Setup(x => x.SystemId).Returns(10);
        headers.Setup(x => x.BusinessId).Returns(20);
        headers.Setup(x => x.LanguageCode).Returns("ru");
        headers.Setup(x => x.CurrencyCode).Returns("RUB");
        headers.Setup(x => x.UserAgentKind).Returns(UserAgentKindEnum.DesktopBrowser);
        headers.Setup(x => x.UserId).Returns(userId);
        headers.Setup(x => x.UserAccessToken).Returns("token");

        integrationEvent.WithHeadersContextMetadata(headers.Object);

        integrationEvent.Metadata[nameof(IHeadersContextAccessor.CorrelationId)].Should().Be(correlationId.ToString());
        integrationEvent.Metadata[nameof(IHeadersContextAccessor.SystemId)].Should().Be("10");
        integrationEvent.Metadata[nameof(IHeadersContextAccessor.BusinessId)].Should().Be("20");
        integrationEvent.Metadata[nameof(IHeadersContextAccessor.LanguageCode)].Should().Be("ru");
        integrationEvent.Metadata[nameof(IHeadersContextAccessor.CurrencyCode)].Should().Be("RUB");
        integrationEvent.Metadata[nameof(IHeadersContextAccessor.UserAgentKind)].Should().Be(UserAgentKindEnum.DesktopBrowser.ToString());
        integrationEvent.Metadata[nameof(IHeadersContextAccessor.UserId)].Should().Be(userId.ToString());
        integrationEvent.Metadata[nameof(IHeadersContextAccessor.UserAccessToken)].Should().Be("token");
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void WithHeadersContextMetadata_ShouldNotDuplicateCorrelationId()
    {
        var integrationEvent = new TestQueueIntegrationEvent();
        integrationEvent.Metadata[nameof(IHeadersContextAccessor.CorrelationId)] = Guid.NewGuid().ToString();
        var headers = new Mock<IHeadersContextAccessor>();
        headers.Setup(x => x.CorrelationId).Returns(Guid.NewGuid());

        var result = integrationEvent.WithHeadersContextMetadata(headers.Object);

        result.Should().BeSameAs(integrationEvent);
        integrationEvent.Metadata.Should().ContainKey(nameof(IHeadersContextAccessor.CorrelationId));
        integrationEvent.Metadata.Count.Should().Be(1);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void WithRowVersionMetadata_ShouldSetRowVersion()
    {
        var integrationEvent = new TestQueueIntegrationEvent();

        integrationEvent.WithRowVersionMetadata();

        integrationEvent.Metadata.Should().ContainKey("RowVersion");
        integrationEvent.GetRowVersionMetadata().Should().BeGreaterThan(0);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void GetRowVersionMetadata_ShouldReturnZero_WhenMissing()
    {
        var integrationEvent = new TestQueueIntegrationEvent();

        integrationEvent.GetRowVersionMetadata().Should().Be(0);
    }
}
