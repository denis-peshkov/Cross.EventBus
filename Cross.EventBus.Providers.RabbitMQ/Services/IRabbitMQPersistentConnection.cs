namespace Cross.EventBus.Providers.RabbitMQ.Services;

public interface IRabbitMqPersistentConnection : IDisposable
{
    bool IsConnected { get; }

    bool TryConnect();

    IModel CreateChannel();
}
