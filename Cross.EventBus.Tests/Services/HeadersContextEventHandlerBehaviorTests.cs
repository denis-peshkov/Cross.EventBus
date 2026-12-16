namespace Cross.EventBus.Tests.Services;

[TestFixture]
public class HeadersContextEventHandlerBehaviorTests
{
    private Mock<IHeadersContextAccessor> _headersMock = null!;
    private HeadersContextEventHandlerBehavior _behavior = null!;

    [SetUp]
    public void SetUp()
    {
        _headersMock = new Mock<IHeadersContextAccessor>();
        _behavior = new HeadersContextEventHandlerBehavior(_headersMock.Object);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void Handle_ShouldDoNothing_WhenMetadataIsEmpty()
    {
        var integrationEvent = new TestQueueIntegrationEvent();

        _behavior.Handle(integrationEvent);

        _headersMock.VerifySet(x => x.CorrelationId = It.IsAny<Guid>(), Times.Never);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void Handle_ShouldDoNothing_WhenCorrelationIdIsInvalid()
    {
        var integrationEvent = new TestQueueIntegrationEvent();
        integrationEvent.Metadata[nameof(IHeadersContextAccessor.CorrelationId)] = "not-a-guid";

        _behavior.Handle(integrationEvent);

        _headersMock.VerifySet(x => x.CorrelationId = It.IsAny<Guid>(), Times.Never);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void Handle_ShouldPopulateHeadersContext_WhenMetadataIsValid()
    {
        var correlationId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var integrationEvent = new TestQueueIntegrationEvent();
        integrationEvent.Metadata[nameof(IHeadersContextAccessor.CorrelationId)] = correlationId.ToString();
        integrationEvent.Metadata[nameof(IHeadersContextAccessor.SystemId)] = "5";
        integrationEvent.Metadata[nameof(IHeadersContextAccessor.BusinessId)] = "7";
        integrationEvent.Metadata[nameof(IHeadersContextAccessor.LanguageCode)] = "en";
        integrationEvent.Metadata[nameof(IHeadersContextAccessor.CurrencyCode)] = "USD";
        integrationEvent.Metadata[nameof(IHeadersContextAccessor.UserId)] = userId.ToString();
        integrationEvent.Metadata[nameof(IHeadersContextAccessor.UserAccessToken)] = "access-token";
        integrationEvent.Metadata[nameof(IHeadersContextAccessor.UserAgentKind)] = UserAgentKindEnum.MobileBrowser.ToString();

        _behavior.Handle(integrationEvent);

        _headersMock.VerifySet(x => x.CorrelationId = correlationId);
        _headersMock.VerifySet(x => x.SystemId = 5);
        _headersMock.VerifySet(x => x.BusinessId = 7);
        _headersMock.VerifySet(x => x.LanguageCode = "en");
        _headersMock.VerifySet(x => x.CurrencyCode = "USD");
        _headersMock.VerifySet(x => x.UserId = userId);
        _headersMock.VerifySet(x => x.UserAccessToken = "access-token");
        _headersMock.VerifySet(x => x.UserAgentKind = UserAgentKindEnum.MobileBrowser);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void Handle_ShouldThrow_WhenUserIdIsMalformed()
    {
        var correlationId = Guid.NewGuid();
        var integrationEvent = new TestQueueIntegrationEvent();
        integrationEvent.Metadata[nameof(IHeadersContextAccessor.CorrelationId)] = correlationId.ToString();
        integrationEvent.Metadata[nameof(IHeadersContextAccessor.UserId)] = "not-a-guid";

        Action act = () => _behavior.Handle(integrationEvent);

        act.Should().Throw<FormatException>();
        _headersMock.VerifySet(x => x.CorrelationId = correlationId);
    }
}
