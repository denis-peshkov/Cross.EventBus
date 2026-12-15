namespace Cross.EventBus.Providers.AzureServiceBus.Services;

public class AzureServiceBusEventBus : IEventBusTransport, IAsyncDisposable
{
    private readonly IAzureServiceBusPersistentConnection _azureServiceBusPersistentConnection;

    private readonly ILogger<AzureServiceBusEventBus> _logger;

    private readonly IEventBusSubscriptionsManager _subsManager;

    private readonly IServiceScopeFactory _serviceScopeFactory;

    private readonly ConcurrentDictionary<string, ServiceBusSender> _senders;

    private readonly Dictionary<string, string> _endpointNames = new Dictionary<string, string>();

    private readonly List<ServiceBusProcessor> _processors;

    private readonly string _subscriptionName;

    private readonly IEndpointNameFormatter _endpointNameFormatter;

    private readonly IEventBatchDispatcher _batchDispatcher;

    private AsyncRetryPolicy _retryPolicy;

    private readonly AsyncRetryPolicy _publishRetryPolicy;

    private bool _disposed;

    private const string EVENT_NAME_KEY = EventBusRetryPolicies.EventNameKey;

    private const string HANDLER_TYPE_NAME = EventBusRetryPolicies.HandlerTypeNameKey;

    private const string INTEGRATION_EVENT_KEY = EventBusRetryPolicies.IntegrationEventKey;

    public AzureServiceBusEventBus(
        IAzureServiceBusPersistentConnection azureServiceBusPersistentConnection,
        ILogger<AzureServiceBusEventBus> logger,
        IEventBusSubscriptionsManager subsManager,
        IServiceScopeFactory serviceScopeFactory,
        string subscriptionClientName,
        IEndpointNameFormatter endpointNameFormatter = null,
        IEventBatchDispatcher batchDispatcher = null)
    {
        _azureServiceBusPersistentConnection = azureServiceBusPersistentConnection;
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _subsManager = subsManager ?? new InMemoryEventBusSubscriptionsManager();
        _serviceScopeFactory = serviceScopeFactory;
        _subscriptionName = subscriptionClientName;
        _endpointNameFormatter = endpointNameFormatter ?? DefaultEndpointNameFormatter.Instance;
        _batchDispatcher = batchDispatcher ?? new EventBatchDispatcher();
        _processors = new List<ServiceBusProcessor>();
        _senders = new ConcurrentDictionary<string, ServiceBusSender>();
        _retryPolicy = EventBusRetryPolicies.CreateProcessRetryPolicy(_logger, _subscriptionName);
        _publishRetryPolicy = CreatePublishRetryPolicy(_logger);
    }

    public async Task PublishAsync(IntegrationEvent @event)
    {
        var eventName = @event.GetType().Name;
        var jsonMessage = JsonSerializer.Serialize(@event, @event.GetType());
        var body = Encoding.UTF8.GetBytes(jsonMessage);

        var message = new ServiceBusMessage
        {
            MessageId = Guid.NewGuid().ToString(),
            Body = new BinaryData(body),
            Subject = eventName,
        };

        var context = new Context
        {
            [EVENT_NAME_KEY] = eventName,
            [INTEGRATION_EVENT_KEY] = @event,
        };

        await _publishRetryPolicy.ExecuteAsync(
            async (ctx) =>
            {
                var sender = _senders.AddOrUpdate(
                    eventName,
                    static (name, connection) => connection.TopicClient.CreateSender(name),
                    static (name, existing, connection) => existing.IsClosed
                        ? connection.TopicClient.CreateSender(name)
                        : existing,
                    _azureServiceBusPersistentConnection);

                await sender.SendMessageAsync(message).ConfigureAwait(false);
            },
            context).ConfigureAwait(false);
    }

    public async Task SubscribeDynamicAsync<TIntegrationEventHandler>(string eventName)
        where TIntegrationEventHandler : IDynamicIntegrationEventHandler
    {
        var subscriptionName = ResolveEndpointName(eventName);

        // Same as typed/batch and Rabbit: first handler for this event name starts the broker consumer.
        var isFirstHandlerForEvent = !_subsManager.HasSubscriptionsForEvent(eventName);
        if (isFirstHandlerForEvent)
        {
            await CreateTopicAndSubscriptionAsync(eventName, subscriptionName).ConfigureAwait(false);
            await EnsureSubjectRuleAsync(eventName, subscriptionName).ConfigureAwait(false);
        }

        _logger.LogInformation("Subscribing to dynamic event {EventName} with {EventHandler}", eventName, typeof(TIntegrationEventHandler).Name);

        _subsManager.AddDynamicSubscription<TIntegrationEventHandler>(eventName);

        if (isFirstHandlerForEvent)
        {
            await RegisterSubscriptionClientMessageHandlerAsync(eventName, subscriptionName).ConfigureAwait(false);
        }
    }

    public async Task SubscribeAsync<TIntegrationEvent, TIntegrationEventHandler>(string? endpointName = null)
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventHandler<TIntegrationEvent>
    {
        var eventName = _subsManager.GetEventKey<TIntegrationEvent>();
        if (!string.IsNullOrWhiteSpace(endpointName))
        {
            _endpointNames[eventName] = endpointName;
        }

        var subscriptionName = ResolveEndpointName(eventName);

        // First in-process handler for this event: ensure topic/rule, register handler, then StartProcessing.
        var isFirstHandlerForEvent = !_subsManager.HasSubscriptionsForEvent<TIntegrationEvent>();
        if (isFirstHandlerForEvent)
        {
            await CreateTopicAndSubscriptionAsync(eventName, subscriptionName).ConfigureAwait(false);
            await EnsureSubjectRuleAsync(eventName, subscriptionName).ConfigureAwait(false);
        }

        _logger.LogInformation("Subscribing to event {EventName} with {EventHandler}", eventName, typeof(TIntegrationEventHandler).Name);

        _subsManager.AddSubscription<TIntegrationEvent, TIntegrationEventHandler>();

        if (isFirstHandlerForEvent)
        {
            await RegisterSubscriptionClientMessageHandlerAsync(eventName, subscriptionName).ConfigureAwait(false);
        }
    }

    public async Task SubscribeBatchAsync<TIntegrationEvent, TIntegrationEventHandler>(
        IntegrationEventBatchOptions options,
        string? endpointName = null)
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventBatchHandler<TIntegrationEvent>
    {
        var eventName = _subsManager.GetEventKey<TIntegrationEvent>();
        if (!string.IsNullOrWhiteSpace(endpointName))
        {
            _endpointNames[eventName] = endpointName;
        }

        var subscriptionName = ResolveEndpointName(eventName);

        var isFirstHandlerForEvent = !_subsManager.HasSubscriptionsForEvent<TIntegrationEvent>();
        if (isFirstHandlerForEvent)
        {
            await CreateTopicAndSubscriptionAsync(eventName, subscriptionName).ConfigureAwait(false);
            await EnsureSubjectRuleAsync(eventName, subscriptionName).ConfigureAwait(false);
        }

        _logger.LogInformation(
            "Subscribing batch handler {EventHandler} to event {EventName}",
            typeof(TIntegrationEventHandler).Name,
            eventName);

        _subsManager.AddBatchSubscription<TIntegrationEvent, TIntegrationEventHandler>(options);

        if (isFirstHandlerForEvent)
        {
            await RegisterSubscriptionClientMessageHandlerAsync(eventName, subscriptionName).ConfigureAwait(false);
        }
    }

    private string ResolveEndpointName(string eventName)
    {
        if (_endpointNames.TryGetValue(eventName, out var endpointName) && !string.IsNullOrWhiteSpace(endpointName))
        {
            return endpointName;
        }

        return _endpointNameFormatter.Format(eventName, _subscriptionName);
    }

    private async Task EnsureSubjectRuleAsync(string eventName, string subscriptionName)
    {
        try
        {
            var isSubExists = await _azureServiceBusPersistentConnection.AdministrationClient
                .SubscriptionExistsAsync(eventName, subscriptionName)
                .ConfigureAwait(false);
            if (!isSubExists)
            {
                return;
            }

            await _azureServiceBusPersistentConnection.AdministrationClient
                .CreateRuleAsync(
                    eventName,
                    subscriptionName,
                    new CreateRuleOptions
                    {
                        Filter = new CorrelationRuleFilter { Subject = eventName },
                        Name = $"{eventName}.{subscriptionName}"
                    })
                .ConfigureAwait(false);
        }
        catch (ServiceBusException)
        {
            _logger.LogWarning("The messaging entity {EventName} already exists", eventName);
        }
    }

    private async Task CreateTopicAndSubscriptionAsync(string eventName, string subscriptionName)
    {
        bool isTopicExists = await _azureServiceBusPersistentConnection.AdministrationClient.TopicExistsAsync(eventName).ConfigureAwait(false);
        if (!isTopicExists)
        {
            try
            {
                await _azureServiceBusPersistentConnection.AdministrationClient.CreateTopicAsync(eventName).ConfigureAwait(false);
            }
            catch (ServiceBusException ex)
            {
                _logger.LogWarning("Error during topic creation. Topic: {EventName}, Reason: {Reason}", eventName, ex.Reason);
            }
        }

        bool isSubExists = await _azureServiceBusPersistentConnection.AdministrationClient.SubscriptionExistsAsync(eventName, subscriptionName).ConfigureAwait(false);
        if (!isSubExists)
        {
            var subOptions = new CreateSubscriptionOptions(eventName, subscriptionName);
            var ruleOptions = new CreateRuleOptions($"{eventName}_{subscriptionName}", new FalseRuleFilter());
            try
            {
                await _azureServiceBusPersistentConnection.AdministrationClient.CreateSubscriptionAsync(subOptions, ruleOptions).ConfigureAwait(false);
            }
            catch (ServiceBusException ex)
            {
                _logger.LogWarning("Error during subscription creation. Topic: {EventName}, Subcription: {SubscriptionName}, Reason: {Reason}", eventName, subscriptionName, ex.Reason);
            }
        }
    }

    public async Task UnsubscribeDynamicAsync<TIntegrationEventHandler>(string eventName)
        where TIntegrationEventHandler : IDynamicIntegrationEventHandler
    {
        _logger.LogInformation("Unsubscribing from dynamic event {EventName}", eventName);

        _subsManager.RemoveDynamicSubscription<TIntegrationEventHandler>(eventName);
        await DeleteSubjectRuleIfNoHandlersLeftAsync(eventName).ConfigureAwait(false);
    }

    public async Task UnsubscribeBatchAsync<TIntegrationEvent, TIntegrationEventHandler>()
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventBatchHandler<TIntegrationEvent>
    {
        _logger.LogInformation(
            "Unsubscribing batch handler {EventHandler} from event {EventName}",
            typeof(TIntegrationEventHandler).Name,
            typeof(TIntegrationEvent).Name);

        _subsManager.RemoveBatchSubscription<TIntegrationEvent, TIntegrationEventHandler>();
        await DeleteSubjectRuleIfNoHandlersLeftAsync<TIntegrationEvent>().ConfigureAwait(false);
    }

    public async Task UnsubscribeAsync<TIntegrationEvent, TIntegrationEventHandler>()
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventHandler<TIntegrationEvent>
    {
        _logger.LogInformation(
            "Unsubscribing from event {EventName} with {EventHandler}",
            typeof(TIntegrationEvent).Name,
            typeof(TIntegrationEventHandler).Name);

        _subsManager.RemoveSubscription<TIntegrationEvent, TIntegrationEventHandler>();
        await DeleteSubjectRuleIfNoHandlersLeftAsync<TIntegrationEvent>().ConfigureAwait(false);
    }

    private async Task DeleteSubjectRuleIfNoHandlersLeftAsync<TIntegrationEvent>()
        where TIntegrationEvent : IntegrationEvent
    {
        if (_subsManager.HasSubscriptionsForEvent<TIntegrationEvent>())
        {
            return;
        }

        await DeleteSubjectRuleIfNoHandlersLeftAsync(_subsManager.GetEventKey<TIntegrationEvent>()).ConfigureAwait(false);
    }

    private async Task DeleteSubjectRuleIfNoHandlersLeftAsync(string eventName)
    {
        if (_subsManager.HasSubscriptionsForEvent(eventName))
        {
            return;
        }

        var subscriptionName = ResolveEndpointName(eventName);

        try
        {
            await _azureServiceBusPersistentConnection
                .AdministrationClient
                .DeleteRuleAsync(eventName, subscriptionName, $"{eventName}.{subscriptionName}")
                .ConfigureAwait(false);
        }
        catch (ServiceBusException ex) when (ex.Reason == ServiceBusFailureReason.MessagingEntityNotFound)
        {
            _logger.LogWarning("The messaging entity {EventName} Could not be found", eventName);
        }

        _endpointNames.Remove(eventName);
    }

    private async Task RegisterSubscriptionClientMessageHandlerAsync(string topicName, string subscriptionName)
    {
        var options = new ServiceBusProcessorOptions { MaxConcurrentCalls = 10, AutoCompleteMessages = false };
        var processor = _azureServiceBusPersistentConnection.TopicClient.CreateProcessor(topicName, subscriptionName, options);

        processor.ProcessMessageAsync +=
            async args =>
            {
                var eventName = args.Message.Subject;
                var messageData = args.Message.Body.ToString();

                // Complete only after handlers succeed; abandon on failure so the broker can redeliver
                // (do not leave the lock to time out after Polly-captured handler failures).
                if (await ProcessEventAsync(eventName, messageData).ConfigureAwait(false))
                {
                    await args.CompleteMessageAsync(args.Message).ConfigureAwait(false);
                }
                else
                {
                    await args.AbandonMessageAsync(args.Message).ConfigureAwait(false);
                }
            };

        processor.ProcessErrorAsync += ErrorHandler;

        _processors.Add(processor);

        await processor.StartProcessingAsync().ConfigureAwait(false);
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

        // Stop/drain processors while subscription map is still intact for in-flight callbacks.
        foreach (var processor in _processors)
        {
            await processor.StopProcessingAsync().ConfigureAwait(false);
            await processor.CloseAsync().ConfigureAwait(false);
        }

        _processors.Clear();
        _subsManager.Clear();
        _disposed = true;
    }

    private Task ErrorHandler(ProcessErrorEventArgs args)
    {
        var ex = args.Exception;
        var context = args.ErrorSource;

        _logger.LogError(ex, "ERROR handling message: {ExceptionMessage} - Context: {@ExceptionContext}", ex.Message, context);

        return Task.CompletedTask;
    }

    internal static AsyncRetryPolicy CreatePublishRetryPolicy(
        ILogger logger,
        int retryCount = 5,
        Func<int, TimeSpan>? sleepDurationProvider = null)
    {
        sleepDurationProvider ??= EventBusRetryPolicies.DefaultSleepDuration;

        return Policy.Handle<ServiceBusException>(ex => ex.IsTransient)
            .Or<TimeoutException>()
            .WaitAndRetryAsync(
                retryCount,
                sleepDurationProvider,
                (ex, time, ctx) =>
                {
                    var integrationEvent = (IntegrationEvent)ctx[INTEGRATION_EVENT_KEY];
                    logger.IntegrationLogWarning(
                        integrationEvent,
                        ex,
                        "Could not publish event {IntegrationEventType} after {TotalSeconds}s with message: {ExceptionMessage}",
                        integrationEvent.GetType().Name,
                        time.TotalSeconds,
                        ex.Message);
                });
    }

    private async Task<bool> ProcessEventAsync(string eventName, string message)
    {
        if (!_subsManager.HasSubscriptionsForEvent(eventName))
        {
            return true;
        }

        try
        {
            var scope = _serviceScopeFactory.CreateAsyncScope();
            await using (scope.ConfigureAwait(false))
            {
                using var _ = new ScopeServiceProviderAccessorContext(scope.ServiceProvider);
                // InvokeHandlersAsync awaits batch EnqueueAsync until flush+Handle — complete only after success.
                await InvokeHandlersAsync(scope.ServiceProvider, eventName, message).ConfigureAwait(false);
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ERROR processing event {EventName}: {ExceptionMessage}", eventName, ex.Message);
            return false;
        }
    }

    private async Task InvokeHandlersAsync(IServiceProvider serviceProvider, string eventName, string message)
    {
        var subscriptions = _subsManager.GetHandlersForEvent(eventName);
        var context = new Context { [EVENT_NAME_KEY] = eventName };
        foreach (var subscription in subscriptions)
        {
            context[HANDLER_TYPE_NAME] = subscription.HandlerType.Name;

            var policyResult = await _retryPolicy.ExecuteAndCaptureAsync(
                    async (_) =>
                    {
                        if (subscription.IsDynamic)
                        {
                            if (serviceProvider.GetService(subscription.HandlerType) is not IDynamicIntegrationEventHandler handler)
                            {
                                return;
                            }

                            using dynamic eventData = JsonDocument.Parse(message);
                            await handler.Handle(eventData).ConfigureAwait(false);
                            return;
                        }

                        var eventType = _subsManager.GetEventTypeByName(eventName);
                        var integrationEvent = JsonSerializer.Deserialize(message, eventType);
                        if (integrationEvent is not IntegrationEvent ev)
                        {
                            return;
                        }

                        if (subscription.IsBatch)
                        {
                            await _batchDispatcher.EnqueueAsync(
                                    ev,
                                    subscription,
                                    eventType,
                                    _serviceScopeFactory)
                                .ConfigureAwait(false);
                            return;
                        }

                        var handlerInstance = serviceProvider.GetService(subscription.HandlerType);
                        if (handlerInstance == null)
                        {
                            return;
                        }

                        var concreteType = typeof(IIntegrationEventHandler<>).MakeGenericType(eventType);
                        var task = (Task)concreteType.GetMethod("Handle")?.Invoke(handlerInstance, new[] { integrationEvent });
                        if (task != null)
                        {
                            await task.ConfigureAwait(false);
                        }
                    },
                    context)
                .ConfigureAwait(false);

            if (policyResult.Outcome == OutcomeType.Failure)
            {
                throw policyResult.FinalException!;
            }
        }
    }
}
