namespace Cross.EventBus.Providers.AzureServiceBus.Services;

/// <summary>
/// Production <see cref="IAzureServiceBusBroker"/> over <see cref="IAzureServiceBusPersistentConnection"/>.
/// </summary>
public sealed class AzureServiceBusBroker : IAzureServiceBusBroker, IAsyncDisposable
{
    private readonly IAzureServiceBusPersistentConnection _connection;
    private readonly ConcurrentDictionary<string, ServiceBusSender> _senders = new();

    public AzureServiceBusBroker(IAzureServiceBusPersistentConnection connection)
    {
        _connection = connection ?? throw new ArgumentNullException(nameof(connection));
    }

    public async Task SendAsync(string topicName, ServiceBusMessage message)
    {
        var sender = _senders.AddOrUpdate(
            topicName,
            static (name, connection) => connection.TopicClient.CreateSender(name),
            static (name, existing, connection) => existing.IsClosed
                ? connection.TopicClient.CreateSender(name)
                : existing,
            _connection);

        await sender.SendMessageAsync(message).ConfigureAwait(false);
    }

    public async Task<bool> TopicExistsAsync(string topicName)
        => await _connection.AdministrationClient.TopicExistsAsync(topicName).ConfigureAwait(false);

    public async Task CreateTopicAsync(string topicName)
        => await _connection.AdministrationClient.CreateTopicAsync(topicName).ConfigureAwait(false);

    public async Task<bool> SubscriptionExistsAsync(string topicName, string subscriptionName)
        => await _connection.AdministrationClient.SubscriptionExistsAsync(topicName, subscriptionName).ConfigureAwait(false);

    public async Task CreateSubscriptionAsync(string topicName, string subscriptionName, string falseFilterRuleName)
    {
        var subOptions = new CreateSubscriptionOptions(topicName, subscriptionName);
        var ruleOptions = new CreateRuleOptions(falseFilterRuleName, new FalseRuleFilter());
        await _connection.AdministrationClient.CreateSubscriptionAsync(subOptions, ruleOptions).ConfigureAwait(false);
    }

    public async Task CreateSubjectRuleAsync(string topicName, string subscriptionName, string ruleName, string subject)
    {
        await _connection.AdministrationClient
            .CreateRuleAsync(
                topicName,
                subscriptionName,
                new CreateRuleOptions
                {
                    Filter = new CorrelationRuleFilter
                    {
                        Subject = subject
                    },
                    Name = ruleName,
                })
            .ConfigureAwait(false);
    }

    public async Task DeleteRuleAsync(string topicName, string subscriptionName, string ruleName)
        => await _connection.AdministrationClient.DeleteRuleAsync(topicName, subscriptionName, ruleName).ConfigureAwait(false);

    public IAzureServiceBusMessageProcessor CreateProcessor(string topicName, string subscriptionName)
    {
        var options = new ServiceBusProcessorOptions
        {
            MaxConcurrentCalls = 10,
            AutoCompleteMessages = false
        };
        var processor = _connection.TopicClient.CreateProcessor(topicName, subscriptionName, options);
        return new AzureServiceBusMessageProcessor(processor);
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var sender in _senders.Values)
        {
            await sender.DisposeAsync().ConfigureAwait(false);
        }

        _senders.Clear();
    }

    private sealed class AzureServiceBusMessageProcessor : IAzureServiceBusMessageProcessor
    {
        private readonly ServiceBusProcessor _processor;

        private Func<AzureServiceBusIncomingMessage, Task>? _processMessageAsync;

        private Func<Exception, string, Task>? _processErrorAsync;

        public AzureServiceBusMessageProcessor(ServiceBusProcessor processor)
        {
            _processor = processor;
            _processor.ProcessMessageAsync += OnProcessMessageAsync;
            _processor.ProcessErrorAsync += OnProcessErrorAsync;
        }

        public event Func<AzureServiceBusIncomingMessage, Task> ProcessMessageAsync
        {
            add
                => _processMessageAsync += value;
            remove
                => _processMessageAsync -= value;
        }

        public event Func<Exception, string, Task> ProcessErrorAsync
        {
            add
                => _processErrorAsync += value;
            remove
                => _processErrorAsync -= value;
        }

        public Task StartProcessingAsync()
            => _processor.StartProcessingAsync();

        public Task StopProcessingAsync()
            => _processor.StopProcessingAsync();

        public async ValueTask DisposeAsync()
        {
            await _processor.CloseAsync().ConfigureAwait(false);
            await _processor.DisposeAsync().ConfigureAwait(false);
        }

        private async Task OnProcessMessageAsync(ProcessMessageEventArgs args)
        {
            var handler = _processMessageAsync;
            if (handler == null)
            {
                return;
            }

            var message = new AzureServiceBusIncomingMessage(
                args.Message.Subject,
                args.Message.Body.ToString(),
                () => args.CompleteMessageAsync(args.Message),
                () => args.AbandonMessageAsync(args.Message));

            await handler(message).ConfigureAwait(false);
        }

        private Task OnProcessErrorAsync(ProcessErrorEventArgs args)
        {
            var handler = _processErrorAsync;
            return handler == null
                ? Task.CompletedTask
                : handler(args.Exception, args.ErrorSource.ToString());
        }
    }
}
