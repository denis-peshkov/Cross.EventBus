namespace Cross.EventBus.Providers.RabbitMQ.Services;

public class DefaultRabbitMqPersistentConnection : IRabbitMqPersistentConnection
{
    private readonly object _syncRoot = new();

    private readonly IConnectionFactory _connectionFactory;

    private readonly ILogger<DefaultRabbitMqPersistentConnection> _logger;

    private readonly int _retryCount;

    private IConnection _connection;

    private bool _disposed;

    public DefaultRabbitMqPersistentConnection(
        IConnectionFactory connectionFactory,
        ILogger<DefaultRabbitMqPersistentConnection> logger,
        int retryCount = 1)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
        _retryCount = retryCount;
    }

    public bool IsConnected => _connection is { IsOpen: true } && !_disposed;

    public IModel CreateChannel()
    {
        if (!IsConnected)
        {
            throw new InvalidOperationException("No RabbitMQ connections are available to perform this action");
        }

        return _connection.CreateModel();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        try
        {
            _connection?.Dispose();
        }
        catch (IOException ex)
        {
            _logger.LogCritical("{Message}", ex.ToString());
        }
    }

    public bool TryConnect()
    {
        _logger.LogInformation("RabbitMQ Client is trying to connect");
        lock (_syncRoot)
        {
            var policy = Policy.Handle<SocketException>()
                .Or<BrokerUnreachableException>()
                .WaitAndRetry(
                    _retryCount,
                    retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                    (ex, time) =>
                    {
                        _logger.LogWarning(
                            ex,
                            "RabbitMQ Client could not connect after {TimeOut}s ({ExceptionMessage})",
                            $"{time.TotalSeconds:n1}",
                            ex.Message
                        );
                    });

            try
            {
                // Execute the retry policy and ensure a non-null connection
                policy.Execute(() =>
                {
                    _connection = _connectionFactory.CreateConnection();
                    if (_connection == null)
                    {
                        throw new InvalidOperationException("Failed to create a RabbitMQ connection.");
                    }
                });

                if (IsConnected)
                {
                    _connection.ConnectionShutdown += OnConnectionShutdown;
                    _connection.CallbackException += OnCallbackException;
                    _connection.ConnectionBlocked += OnConnectionBlocked;

                    _logger.LogInformation(
                        "RabbitMQ Client acquired a persistent connection to '{HostName}' and is subscribed to failure events",
                        _connection.Endpoint?.HostName
                    );

                    return true;
                }
            }
            catch (Exception ex)
            {
                _logger.LogCritical(ex, "FATAL ERROR: RabbitMQ connections could not be created and opened");
            }

            return false;
        }
    }


    private void OnConnectionBlocked(object sender, ConnectionBlockedEventArgs e)
    {
        if (_disposed)
        {
            return;
        }

        _logger.LogWarning("A RabbitMQ connection is shutdown. Trying to re-connect...");
        TryConnect();
    }

    private void OnCallbackException(object sender, CallbackExceptionEventArgs e)
    {
        if (_disposed)
        {
            return;
        }

        _logger.LogWarning("A RabbitMQ connection throw exception. Trying to re-connect...");
        TryConnect();
    }

    private void OnConnectionShutdown(object sender, ShutdownEventArgs reason)
    {
        if (_disposed)
        {
            return;
        }

        _logger.LogWarning("A RabbitMQ connection is on shutdown. Trying to re-connect...");
        TryConnect();
    }
}
