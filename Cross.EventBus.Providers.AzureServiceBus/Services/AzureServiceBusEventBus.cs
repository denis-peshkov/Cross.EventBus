namespace Cross.EventBus.Providers.AzureServiceBus.Services;

public class AzureServiceBusEventBus : IEventBusTransport, IAsyncDisposable
{
    private readonly IAzureServiceBusBroker _broker;

    private readonly ILogger<AzureServiceBusEventBus> _logger;

    private readonly IEventBusSubscriptionsManager _subsManager;

    private readonly IServiceScopeFactory _serviceScopeFactory;

    private readonly Dictionary<string, string> _endpointNames = new Dictionary<string, string>();

    private readonly List<IAzureServiceBusMessageProcessor> _processors;

    private readonly SemaphoreSlim _consumerSync = new SemaphoreSlim(1, 1);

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
        IAzureServiceBusBroker broker,
        ILogger<AzureServiceBusEventBus> logger,
        IEventBusSubscriptionsManager subsManager,
        IServiceScopeFactory serviceScopeFactory,
        string subscriptionClientName,
        IEndpointNameFormatter endpointNameFormatter = null,
        IEventBatchDispatcher batchDispatcher = null)
    {
        _broker = broker ?? throw new ArgumentNullException(nameof(broker));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _subsManager = subsManager ?? new InMemoryEventBusSubscriptionsManager();
        _serviceScopeFactory = serviceScopeFactory;
        _subscriptionName = subscriptionClientName;
        _endpointNameFormatter = endpointNameFormatter ?? DefaultEndpointNameFormatter.Instance;
        _batchDispatcher = batchDispatcher ?? new EventBatchDispatcher();
        _processors = new List<IAzureServiceBusMessageProcessor>();
        _retryPolicy = EventBusRetryPolicies.CreateProcessRetryPolicy(_logger, _subscriptionName);
        _publishRetryPolicy = CreatePublishRetryPolicy(_logger);
    }

    /// <summary>
    /// Convenience overload for callers that still hold <see cref="IAzureServiceBusPersistentConnection"/>.
    /// </summary>
    public AzureServiceBusEventBus(
        IAzureServiceBusPersistentConnection azureServiceBusPersistentConnection,
        ILogger<AzureServiceBusEventBus> logger,
        IEventBusSubscriptionsManager subsManager,
        IServiceScopeFactory serviceScopeFactory,
        string subscriptionClientName,
        IEndpointNameFormatter endpointNameFormatter = null,
        IEventBatchDispatcher batchDispatcher = null)
        : this(
            new AzureServiceBusBroker(azureServiceBusPersistentConnection),
            logger,
            subsManager,
            serviceScopeFactory,
            subscriptionClientName,
            endpointNameFormatter,
            batchDispatcher)
    {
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
                async (_) => await _broker.SendAsync(eventName, message).ConfigureAwait(false),
                context)
            .ConfigureAwait(false);
    }

    public async Task SubscribeDynamicAsync<TIntegrationEventHandler>(string eventName)
        where TIntegrationEventHandler : IDynamicIntegrationEventHandler
    {
        _logger.LogInformation("Subscribing to dynamic event {EventName} with {EventHandler}", eventName, typeof(TIntegrationEventHandler).Name);

        await _consumerSync.WaitAsync().ConfigureAwait(false);
        try
        {
            // Same as typed/batch and Rabbit: first handler for this event name starts the broker consumer.
            var isFirstHandlerForEvent = !_subsManager.HasSubscriptionsForEvent(eventName);
            var subscriptionName = ResolveEndpointName(eventName);
            if (isFirstHandlerForEvent)
            {
                await CreateTopicAndSubscriptionAsync(eventName, subscriptionName).ConfigureAwait(false);
                await EnsureSubjectRuleAsync(eventName, subscriptionName).ConfigureAwait(false);
            }

            _subsManager.AddDynamicSubscription<TIntegrationEventHandler>(eventName);
            if (isFirstHandlerForEvent)
            {
                await RegisterSubscriptionClientMessageHandlerAsync(eventName, subscriptionName).ConfigureAwait(false);
            }
        }
        finally
        {
            _consumerSync.Release();
        }
    }

    public async Task SubscribeAsync<TIntegrationEvent, TIntegrationEventHandler>(string? endpointName = null)
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventHandler<TIntegrationEvent>
    {
        var eventName = _subsManager.GetEventKey<TIntegrationEvent>();
        _logger.LogInformation("Subscribing to event {EventName} with {EventHandler}", eventName, typeof(TIntegrationEventHandler).Name);

        await _consumerSync.WaitAsync().ConfigureAwait(false);
        try
        {
            // First in-process handler for this event: ensure topic/rule, register handler, then StartProcessing.
            var isFirstHandlerForEvent = !_subsManager.HasSubscriptionsForEvent(eventName);
            RememberEndpointName(eventName, endpointName, isFirstHandlerForEvent);
            var subscriptionName = ResolveEndpointName(eventName);
            if (isFirstHandlerForEvent)
            {
                await CreateTopicAndSubscriptionAsync(eventName, subscriptionName).ConfigureAwait(false);
                await EnsureSubjectRuleAsync(eventName, subscriptionName).ConfigureAwait(false);
            }

            _subsManager.AddSubscription<TIntegrationEvent, TIntegrationEventHandler>();
            if (isFirstHandlerForEvent)
            {
                await RegisterSubscriptionClientMessageHandlerAsync(eventName, subscriptionName).ConfigureAwait(false);
            }
        }
        finally
        {
            _consumerSync.Release();
        }
    }

    public async Task SubscribeBatchAsync<TIntegrationEvent, TIntegrationEventHandler>(
        IntegrationEventBatchOptions options,
        string? endpointName = null)
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventBatchHandler<TIntegrationEvent>
    {
        var eventName = _subsManager.GetEventKey<TIntegrationEvent>();
        _logger.LogInformation(
            "Subscribing batch handler {EventHandler} to event {EventName}",
            typeof(TIntegrationEventHandler).Name,
            eventName);

        await _consumerSync.WaitAsync().ConfigureAwait(false);
        try
        {
            var isFirstHandlerForEvent = !_subsManager.HasSubscriptionsForEvent(eventName);
            RememberEndpointName(eventName, endpointName, isFirstHandlerForEvent);
            var subscriptionName = ResolveEndpointName(eventName);
            if (isFirstHandlerForEvent)
            {
                await CreateTopicAndSubscriptionAsync(eventName, subscriptionName).ConfigureAwait(false);
                await EnsureSubjectRuleAsync(eventName, subscriptionName).ConfigureAwait(false);
            }

            _subsManager.AddBatchSubscription<TIntegrationEvent, TIntegrationEventHandler>(options);
            if (isFirstHandlerForEvent)
            {
                await RegisterSubscriptionClientMessageHandlerAsync(eventName, subscriptionName).ConfigureAwait(false);
            }
        }
        finally
        {
            _consumerSync.Release();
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

    // Caller holds _consumerSync. Override applies only on the first handler for the event.
    private void RememberEndpointName(string eventName, string? endpointName, bool isFirstHandlerForEvent)
    {
        if (!isFirstHandlerForEvent || string.IsNullOrWhiteSpace(endpointName))
        {
            return;
        }

        _endpointNames[eventName] = endpointName!;
    }

    private async Task EnsureSubjectRuleAsync(string eventName, string subscriptionName)
    {
        try
        {
            var isSubExists = await _broker.SubscriptionExistsAsync(eventName, subscriptionName).ConfigureAwait(false);
            if (!isSubExists)
            {
                return;
            }

            await _broker
                .CreateSubjectRuleAsync(eventName, subscriptionName, $"{eventName}.{subscriptionName}", eventName)
                .ConfigureAwait(false);
        }
        catch (ServiceBusException)
        {
            _logger.LogWarning("The messaging entity {EventName} already exists", eventName);
        }
    }

    private async Task CreateTopicAndSubscriptionAsync(string eventName, string subscriptionName)
    {
        bool isTopicExists = await _broker.TopicExistsAsync(eventName).ConfigureAwait(false);
        if (!isTopicExists)
        {
            try
            {
                await _broker.CreateTopicAsync(eventName).ConfigureAwait(false);
            }
            catch (ServiceBusException ex)
            {
                _logger.LogWarning("Error during topic creation. Topic: {EventName}, Reason: {Reason}", eventName, ex.Reason);
            }
        }

        bool isSubExists = await _broker.SubscriptionExistsAsync(eventName, subscriptionName).ConfigureAwait(false);
        if (!isSubExists)
        {
            try
            {
                await _broker
                    .CreateSubscriptionAsync(eventName, subscriptionName, $"{eventName}_{subscriptionName}")
                    .ConfigureAwait(false);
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

        await _consumerSync.WaitAsync().ConfigureAwait(false);
        try
        {
            _subsManager.RemoveDynamicSubscription<TIntegrationEventHandler>(eventName);
            await DeleteSubjectRuleIfNoHandlersLeftAsync(eventName).ConfigureAwait(false);
        }
        finally
        {
            _consumerSync.Release();
        }
    }

    public async Task UnsubscribeBatchAsync<TIntegrationEvent, TIntegrationEventHandler>()
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventBatchHandler<TIntegrationEvent>
    {
        _logger.LogInformation(
            "Unsubscribing batch handler {EventHandler} from event {EventName}",
            typeof(TIntegrationEventHandler).Name,
            typeof(TIntegrationEvent).Name);

        await _consumerSync.WaitAsync().ConfigureAwait(false);
        try
        {
            _subsManager.RemoveBatchSubscription<TIntegrationEvent, TIntegrationEventHandler>();
            await DeleteSubjectRuleIfNoHandlersLeftAsync(_subsManager.GetEventKey<TIntegrationEvent>()).ConfigureAwait(false);
        }
        finally
        {
            _consumerSync.Release();
        }
    }

    public async Task UnsubscribeAsync<TIntegrationEvent, TIntegrationEventHandler>()
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventHandler<TIntegrationEvent>
    {
        _logger.LogInformation(
            "Unsubscribing from event {EventName} with {EventHandler}",
            typeof(TIntegrationEvent).Name,
            typeof(TIntegrationEventHandler).Name);

        await _consumerSync.WaitAsync().ConfigureAwait(false);
        try
        {
            _subsManager.RemoveSubscription<TIntegrationEvent, TIntegrationEventHandler>();
            await DeleteSubjectRuleIfNoHandlersLeftAsync(_subsManager.GetEventKey<TIntegrationEvent>()).ConfigureAwait(false);
        }
        finally
        {
            _consumerSync.Release();
        }
    }

    // Caller holds _consumerSync.
    private async Task DeleteSubjectRuleIfNoHandlersLeftAsync(string eventName)
    {
        if (_subsManager.HasSubscriptionsForEvent(eventName))
        {
            return;
        }

        var subscriptionName = ResolveEndpointName(eventName);

        try
        {
            await _broker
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
        var processor = _broker.CreateProcessor(topicName, subscriptionName);

        processor.ProcessMessageAsync +=
            async message =>
            {
                // Complete only after handlers succeed; abandon on failure so the broker can redeliver
                // (do not leave the lock to time out after Polly-captured handler failures).
                if (await ProcessEventAsync(message.Subject, message.Body).ConfigureAwait(false))
                {
                    await message.CompleteAsync().ConfigureAwait(false);
                }
                else
                {
                    await message.AbandonAsync().ConfigureAwait(false);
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

        await _consumerSync.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_disposed)
            {
                return;
            }

            // Stop/drain processors while subscription map is still intact for in-flight callbacks.
            foreach (var processor in _processors)
            {
                await processor.StopProcessingAsync().ConfigureAwait(false);
                await processor.DisposeAsync().ConfigureAwait(false);
            }

            _processors.Clear();
            _endpointNames.Clear();
            _subsManager.Clear();
            _disposed = true;
        }
        finally
        {
            _consumerSync.Release();
        }
    }

    private Task ErrorHandler(Exception exception, string errorSource)
    {
        _logger.LogError(
            exception,
            "ERROR handling message: {ExceptionMessage} - Context: {@ExceptionContext}",
            exception.Message,
            errorSource);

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
        var context = new Context
        {
            [EVENT_NAME_KEY] = eventName
        };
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

                        ProcessEventHandlerBehaviours(serviceProvider, ev);

                        var handlerInstance = serviceProvider.GetService(subscription.HandlerType);
                        if (handlerInstance == null)
                        {
                            return;
                        }

                        var concreteType = typeof(IIntegrationEventHandler<>).MakeGenericType(eventType);
                        var task = (Task)concreteType.GetMethod("Handle")
                            ?.Invoke(
                                handlerInstance,
                                new[]
                                {
                                    integrationEvent
                                });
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

    private void ProcessEventHandlerBehaviours(IServiceProvider serviceProvider, IntegrationEvent integrationEvent)
    {
        try
        {
            foreach (var handlerBehavior in serviceProvider.GetServices<IIntegrationEventHandlerBehavior>())
            {
                handlerBehavior.Handle(integrationEvent);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error occurred while executing handler behavior for event {EventName}",
                integrationEvent.GetType().Name);
        }
    }
}
