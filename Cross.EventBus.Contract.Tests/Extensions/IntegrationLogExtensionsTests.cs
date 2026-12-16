namespace Cross.EventBus.Contract.Tests.Extensions;

[TestFixture]
public class IntegrationLogExtensionsTests
{
    private Mock<ILogger> _logger = null!;
    private TestIntegrationEvent _integrationEvent = null!;

    [SetUp]
    public void SetUp()
    {
        _logger = new Mock<ILogger>();
        _logger.Setup(x => x.IsEnabled(It.IsAny<LogLevel>())).Returns(true);
        _integrationEvent = new TestIntegrationEvent();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    [TestCase(LogLevel.Trace)]
    [TestCase(LogLevel.Debug)]
    [TestCase(LogLevel.Information)]
    [TestCase(LogLevel.Warning)]
    [TestCase(LogLevel.Error)]
    [TestCase(LogLevel.Critical)]
    public void IntegrationLog_Overloads_ShouldForwardToLogger(LogLevel level)
    {
        switch (level)
        {
            case LogLevel.Trace:
                _logger.Object.IntegrationLogTrace(_integrationEvent, "msg {Arg}", 1);
                _logger.Object.IntegrationLogTrace(_integrationEvent, new InvalidOperationException("x"), "msg {Arg}", 1);
                break;
            case LogLevel.Debug:
                _logger.Object.IntegrationLogDebug(_integrationEvent, "msg {Arg}", 1);
                _logger.Object.IntegrationLogDebug(_integrationEvent, new InvalidOperationException("x"), "msg {Arg}", 1);
                break;
            case LogLevel.Information:
                _logger.Object.IntegrationLogInformation(_integrationEvent, "msg {Arg}", 1);
                _logger.Object.IntegrationLogInformation(_integrationEvent, new InvalidOperationException("x"), "msg {Arg}", 1);
                break;
            case LogLevel.Warning:
                _logger.Object.IntegrationLogWarning(_integrationEvent, "msg {Arg}", 1);
                _logger.Object.IntegrationLogWarning(_integrationEvent, new InvalidOperationException("x"), "msg {Arg}", 1);
                break;
            case LogLevel.Error:
                _logger.Object.IntegrationLogError(_integrationEvent, "msg {Arg}", 1);
                _logger.Object.IntegrationLogError(_integrationEvent, new InvalidOperationException("x"), "msg {Arg}", 1);
                break;
            case LogLevel.Critical:
                _logger.Object.IntegrationLogCritical(_integrationEvent, "msg {Arg}", 1);
                _logger.Object.IntegrationLogCritical(_integrationEvent, new InvalidOperationException("x"), "msg {Arg}", 1);
                break;
        }

        _logger.Verify(
            x => x.Log(
                level,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Exactly(2));
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void IntegrationLog_WithEventNameAndService_ShouldForward()
    {
        _logger.Object.IntegrationLog("OrderCreated", "orders", LogLevel.Debug, "queued");
        _logger.Object.IntegrationLog("OrderCreated", "orders", LogLevel.Error, new InvalidOperationException("fail"), "failed");

        _logger.Verify(
            x => x.Log(
                It.IsAny<LogLevel>(),
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Exactly(2));
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void IntegrationLog_ShouldNotCallLogger_WhenLevelDisabled()
    {
        _logger.Setup(x => x.IsEnabled(LogLevel.Debug)).Returns(false);

        _logger.Object.IntegrationLogDebug(_integrationEvent, "should not log");

        _logger.Verify(
            x => x.Log(
                It.IsAny<LogLevel>(),
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Never);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void IntegrationLog_ShouldStillLog_WhenEventSerializationFails()
    {
        var unserializable = new UnserializableIntegrationEvent();

        var act = () => _logger.Object.IntegrationLogInformation(unserializable, "still logged {Arg}", 1);

        act.Should().NotThrow();
        _logger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void PrivateIntegrationLog_WithoutException_ShouldForward()
    {
        var method = typeof(IntegrationLogExtensions)
            .GetMethods(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
            .Single(m => m.Name == "IntegrationLog"
                && m.GetParameters().Length == 5
                && m.GetParameters()[3].ParameterType == typeof(string));

        method.Invoke(null, new object?[] { _logger.Object, _integrationEvent, LogLevel.Debug, "private {Arg}", new object?[] { 1 } });

        _logger.Verify(
            x => x.Log(
                LogLevel.Debug,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.AtLeastOnce);
    }
}
