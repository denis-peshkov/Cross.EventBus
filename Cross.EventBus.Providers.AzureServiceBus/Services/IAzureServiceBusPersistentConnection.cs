namespace Cross.EventBus.Providers.AzureServiceBus.Services;

public interface IAzureServiceBusPersistentConnection : IAsyncDisposable
{
    ServiceBusClient TopicClient { get; }

    ServiceBusAdministrationClient AdministrationClient { get; }
}
