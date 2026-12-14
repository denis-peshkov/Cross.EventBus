namespace Cross.EventBus.Tests.Services;

[TestFixture]
public class HeadersContextEventEnricherTests
{
    [Test]
    [Category(TestCategory.UNIT)]
    public void Enrich_ShouldPopulateHeadersAndRowVersion()
    {
        var correlationId = Guid.NewGuid();
        var headers = new Mock<IHeadersContextAccessor>();
        headers.Setup(x => x.CorrelationId).Returns(correlationId);
        headers.Setup(x => x.SystemId).Returns(1);
        headers.Setup(x => x.BusinessId).Returns(2);
        headers.Setup(x => x.LanguageCode).Returns("en");
        headers.Setup(x => x.CurrencyCode).Returns("USD");
        headers.Setup(x => x.UserAgentKind).Returns(UserAgentKindEnum.DesktopBrowser);
        headers.Setup(x => x.UserId).Returns(Guid.NewGuid());
        headers.Setup(x => x.UserAccessToken).Returns("token");

        var enricher = new HeadersContextEventEnricher(headers.Object);
        var integrationEvent = new TestQueueIntegrationEvent();

        enricher.Enrich(integrationEvent);

        integrationEvent.Metadata.Should().ContainKey(nameof(IHeadersContextAccessor.CorrelationId));
        integrationEvent.Metadata.Should().ContainKey("RowVersion");
        integrationEvent.GetRowVersionMetadata().Should().BeGreaterThan(0);
    }
}
