namespace Cross.EventBus.Providers.AzureServiceBus.Services;

/// <summary>
/// Incoming broker message with explicit settle callbacks (complete / abandon).
/// </summary>
public sealed class AzureServiceBusIncomingMessage
{
    public AzureServiceBusIncomingMessage(
        string subject,
        string body,
        Func<Task> completeAsync,
        Func<Task> abandonAsync)
    {
        Subject = subject;
        Body = body;
        CompleteAsync = completeAsync;
        AbandonAsync = abandonAsync;
    }

    public string Subject { get; }

    public string Body { get; }

    public Func<Task> CompleteAsync { get; }

    public Func<Task> AbandonAsync { get; }
}
