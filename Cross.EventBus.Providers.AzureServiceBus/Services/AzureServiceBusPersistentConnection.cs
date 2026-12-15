namespace Cross.EventBus.Providers.AzureServiceBus.Services;

public class AzureServiceBusPersistentConnection : IAzureServiceBusPersistentConnection
{
    private bool _disposed;

    private ServiceBusClient _topicClient;

    private readonly ServiceBusAdministrationClient _subscriptionClient;

    private readonly string _serviceBusConnectionString;

    public AzureServiceBusPersistentConnection(string serviceBusConnectionString)
    {
        _serviceBusConnectionString = serviceBusConnectionString;
        _subscriptionClient = new ServiceBusAdministrationClient(_serviceBusConnectionString);
        _topicClient = new ServiceBusClient(_serviceBusConnectionString);
    }

    public ServiceBusClient TopicClient
    {
        get
        {
            if (_topicClient.IsClosed)
            {
                _topicClient = new ServiceBusClient(_serviceBusConnectionString);
            }

            return _topicClient;
        }
    }

    public ServiceBusAdministrationClient AdministrationClient => _subscriptionClient;

    public ServiceBusClient CreateModel()
    {
        if (_topicClient.IsClosed)
        {
            _topicClient = new ServiceBusClient(_serviceBusConnectionString);
        }

        return _topicClient;
    }

    public async ValueTask DisposeAsync()
    {
        await DisposeAsyncCore().ConfigureAwait(false);
        GC.SuppressFinalize(this);
    }

    protected virtual async ValueTask DisposeAsyncCore()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        await _topicClient.DisposeAsync().ConfigureAwait(false);
    }
}
