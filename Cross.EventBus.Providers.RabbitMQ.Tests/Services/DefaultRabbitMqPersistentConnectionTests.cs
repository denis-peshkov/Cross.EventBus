namespace Cross.EventBus.Providers.RabbitMQ.Tests.Services;

[TestFixture]
public class DefaultRabbitMqPersistentConnectionTests
{
    private Mock<IConnectionFactory> _connectionFactoryMock;
    private Mock<IConnection> _connectionMock;
    private Mock<IModel> _channelMock;
    private Mock<ILogger<DefaultRabbitMqPersistentConnection>> _loggerMock;
    private DefaultRabbitMqPersistentConnection _persistentConnection;

    [SetUp]
    public void SetUp()
    {
        _connectionFactoryMock = new Mock<IConnectionFactory>();
        _connectionMock = new Mock<IConnection>();
        _channelMock = new Mock<IModel>();
        _loggerMock = new Mock<ILogger<DefaultRabbitMqPersistentConnection>>();

        // Default behavior for creating a connection
        _connectionFactoryMock
            .Setup(factory => factory.CreateConnection())
            .Returns(_connectionMock.Object);

        // Default behavior for creating a channel
        _connectionMock
            .Setup(conn => conn.CreateModel())
            .Returns(_channelMock.Object);
        _connectionMock
            .Setup(conn => conn.IsOpen)
            .Returns(true);

        _persistentConnection = new DefaultRabbitMqPersistentConnection(
            _connectionFactoryMock.Object,
            _loggerMock.Object,
            retryCount: 2
        );
    }

    [TearDown]
    public void TearDown()
    {
        _persistentConnection?.Dispose();
    }

    #region TryConnect Tests

    [Test]
    [Category(TestCategory.UNIT)]
    public void TryConnect_ShouldEstablishConnection_Successfully()
    {
        // Act
        var result = _persistentConnection.TryConnect();

        // Assert
        result.Should().BeTrue();
        _connectionFactoryMock.Verify(factory => factory.CreateConnection(), Times.Once);
        _connectionMock.VerifyAdd(conn => conn.ConnectionShutdown += It.IsAny<EventHandler<ShutdownEventArgs>>(), Times.Once);
        _loggerMock.Verify(
            m => m.Log(
                It.Is<LogLevel>(level => level == LogLevel.Information),                // Check LogLevel
                It.IsAny<EventId>(),                                                    // Ignore EventId
                It.Is<It.IsAnyType>((state, type) =>                              // Match the Log message
                    state.ToString() == "RabbitMQ Client acquired a persistent connection to '(null)' and is subscribed to failure events"), // Compare the Log message
                It.IsAny<Exception>(),                                                  // Ignore Exception
                It.Is<Func<It.IsAnyType, Exception, string>>((v, t) => true) // Ignore formatter
            ),
            Times.AtLeastOnce);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task TryConnect_ShouldRetryConnection_WhenConnectionFailsInitially()
    {
        // Arrange: Simulate connection failure on first attempt
        _connectionFactoryMock
            .SetupSequence(factory => factory.CreateConnection())
            .Throws(new BrokerUnreachableException(new Exception("Connection failed")))
            .Throws(new BrokerUnreachableException(new Exception("Connection failed")))
            .Returns(_connectionMock.Object);

        // Act
        var result = _persistentConnection.TryConnect();

        // Assert
        result.Should().BeTrue();
        _connectionFactoryMock.Verify(factory => factory.CreateConnection(), Times.Exactly(3)); // Retried 2 times before succeeding
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, t) =>
                    state.ToString().Contains("RabbitMQ Client could not connect after")),
                It.IsAny<Exception>(),
                (Func<It.IsAnyType, Exception, string>)It.IsAny<object>()),
            Times.AtLeast(2));
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, t) =>
                    state.ToString().Contains("RabbitMQ Client acquired a persistent connection to '(null)' and is subscribed to failure events")),
                It.IsAny<Exception>(),
                (Func<It.IsAnyType, Exception, string>)It.IsAny<object>()),
            Times.Once);
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public async Task TryConnect_ShouldFailAfterMaxRetries_WhenConnectionFails()
    {
        // Arrange: Simulate persistent connection failure
        _connectionFactoryMock
            .Setup(factory => factory.CreateConnection())
            .Throws(new BrokerUnreachableException(new Exception("Connection failed")));

        //Act
        var result = _persistentConnection.TryConnect();

        // Assert
        result.Should().BeFalse();
        _connectionFactoryMock.Verify(factory => factory.CreateConnection(), Times.Exactly(3));  // Retried 2 times at all
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Critical,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, t) =>
                    state.ToString().Contains("FATAL ERROR: RabbitMQ connections could not be created and opened")),
                It.IsAny<Exception>(),
                (Func<It.IsAnyType, Exception, string>)It.IsAny<object>()),
            Times.Once);
    }

    #endregion

    #region IsConnected Tests

    [Test]
    [Category(TestCategory.UNIT)]
    public void IsConnected_ShouldBeTrue_WhenConnectionIsOpen()
    {
        // Arrange
        _connectionMock.Setup(conn => conn.IsOpen).Returns(true);
        _persistentConnection.TryConnect();

        // Act
        var result = _persistentConnection.IsConnected;

        // Assert
        result.Should().BeTrue();
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void IsConnected_ShouldBeFalse_WhenConnectionIsClosed()
    {
        // Arrange
        _connectionMock.Setup(conn => conn.IsOpen).Returns(false);
        _persistentConnection.TryConnect();

        // Act
        var result = _persistentConnection.IsConnected;

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region CreateChannel Tests

    [Test]
    [Category(TestCategory.UNIT)]
    public void CreateChannel_ShouldThrowException_WhenNotConnected()
    {
        // Act
        Action act = () => _persistentConnection.CreateChannel();

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("No RabbitMQ connections are available to perform this action");
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void CreateChannel_ShouldReturnChannel_WhenConnected()
    {
        // Arrange
        _connectionMock.Setup(conn => conn.IsOpen).Returns(true);
        _persistentConnection.TryConnect();

        // Act
        var channel = _persistentConnection.CreateChannel();

        // Assert
        channel.Should().NotBeNull();
        _connectionMock.Verify(conn => conn.CreateModel(), Times.Once);
    }

    #endregion

    #region Dispose Tests

    [Test]
    [Category(TestCategory.UNIT)]
    public void Dispose_ShouldDisposeConnection_WhenCalled()
    {
        // Arrange
        _persistentConnection.TryConnect();

        // Act
        _persistentConnection.Dispose();

        // Assert
        _connectionMock.Verify(conn => conn.Dispose(), Times.Once);
    }

    #endregion

    #region Event Handlers Tests

    [Test]
    [Category(TestCategory.UNIT)]
    public void OnConnectionShutdown_ShouldRetryConnection_WhenTriggered()
    {
        // Arrange
        _persistentConnection.TryConnect();

        // Act
        _connectionMock.Raise(
            conn => conn.ConnectionShutdown += null,
            new ShutdownEventArgs(ShutdownInitiator.Application, 320, "Connection closed")
        );

        // Assert
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, t) =>
                    state.ToString().Contains("A RabbitMQ connection is on shutdown. Trying to re-connect...")),
                It.IsAny<Exception>(),
                (Func<It.IsAnyType, Exception, string>)It.IsAny<object>()),
            Times.Once);
        _connectionFactoryMock.Verify(factory => factory.CreateConnection(), Times.AtLeast(2)); // Initial connect + reconnect
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void OnCallbackException_ShouldRetryConnection_WhenTriggered()
    {
        // Arrange
        _persistentConnection.TryConnect();

        // Act
        _connectionMock.Raise(
            conn => conn.CallbackException += null,
            new CallbackExceptionEventArgs(new IOException("Callback exception"))
        );

        // Assert
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, t) =>
                    state.ToString().Contains("A RabbitMQ connection throw exception. Trying to re-connect...")),
                It.IsAny<Exception>(),
                (Func<It.IsAnyType, Exception, string>)It.IsAny<object>()),
            Times.Once);
        _connectionFactoryMock.Verify(factory => factory.CreateConnection(), Times.AtLeast(2)); // Initial connect + reconnect
    }

    [Test]
    [Category(TestCategory.UNIT)]
    public void OnConnectionBlocked_ShouldRetryConnection_WhenTriggered()
    {
        // Arrange
        _persistentConnection.TryConnect();

        // Act
        _connectionMock.Raise(
            conn => conn.ConnectionBlocked += null,
            new ConnectionBlockedEventArgs("Blocking reason")
        );

        // Assert
        _loggerMock.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, t) =>
                    state.ToString().Contains("A RabbitMQ connection is shutdown. Trying to re-connect...")),
                It.IsAny<Exception>(),
                (Func<It.IsAnyType, Exception, string>)It.IsAny<object>()),
            Times.Once);
        _connectionFactoryMock.Verify(factory => factory.CreateConnection(), Times.AtLeast(2)); // Initial connect + reconnect
    }

    #endregion
}
