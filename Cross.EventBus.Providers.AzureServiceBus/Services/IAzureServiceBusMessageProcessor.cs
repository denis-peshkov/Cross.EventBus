namespace Cross.EventBus.Providers.AzureServiceBus.Services;

/// <summary>
/// Mockable subscription processor (wraps <see cref="ServiceBusProcessor"/>).
/// </summary>
public interface IAzureServiceBusMessageProcessor : IAsyncDisposable
{
    event Func<AzureServiceBusIncomingMessage, Task> ProcessMessageAsync;

    event Func<Exception, string, Task> ProcessErrorAsync;

    Task StartProcessingAsync();

    Task StopProcessingAsync();
}
