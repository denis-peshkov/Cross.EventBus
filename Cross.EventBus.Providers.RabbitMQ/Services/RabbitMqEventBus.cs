namespace Cross.EventBus.Providers.RabbitMQ.Services;

public class RabbitMqEventBus : IEventBusTransport, IDisposable
{
    private readonly IRabbitMqPersistentConnection _persistentConnection;

    private readonly ILogger<RabbitMqEventBus> _logger;

    private readonly IEventBusSubscriptionsManager _subsManager;

    private readonly IServiceScopeFactory _serviceScopeFactory;

    private readonly int _retryCount;

    private readonly Dictionary<string, IModel> _consumerChannels = new Dictionary<string, IModel>();

    private readonly Dictionary<string, string> _endpointNames = new Dictionary<string, string>();

    private readonly SemaphoreSlim _consumerSync = new SemaphoreSlim(1, 1);

    private readonly string _serviceName;

    private readonly IEndpointNameFormatter _endpointNameFormatter;

    private readonly IEventBatchDispatcher _batchDispatcher;

    private readonly AsyncRetryPolicy _retryPolicy;

    private const string EVENT_NAME_KEY = EventBusRetryPolicies.EventNameKey;

    private const string HANDLER_TYPE_NAME = EventBusRetryPolicies.HandlerTypeNameKey;

    public RabbitMqEventBus(
        IRabbitMqPersistentConnection persistentConnection,
        ILogger<RabbitMqEventBus> logger,
        IServiceScopeFactory iServiceScopeFactory,
        IEventBusSubscriptionsManager subsManager,
        string serviceName = null,
        int retryCount = 1,
        IEndpointNameFormatter endpointNameFormatter = null,
        IEventBatchDispatcher batchDispatcher = null)
    {
        _persistentConnection = persistentConnection;
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _subsManager = subsManager ?? new InMemoryEventBusSubscriptionsManager();
        _serviceName = serviceName;
        _serviceScopeFactory = iServiceScopeFactory;
        _retryCount = retryCount;
        _endpointNameFormatter = endpointNameFormatter ?? DefaultEndpointNameFormatter.Instance;
        _batchDispatcher = batchDispatcher ?? new EventBatchDispatcher();
        _subsManager.OnEventRemoved += SubsManager_OnEventRemoved;
        _retryPolicy = EventBusRetryPolicies.CreateProcessRetryPolicy(_logger, _serviceName, _retryCount);
    }

    // Runs under Unsubscribe* which already holds _consumerSync (SemaphoreSlim is not reentrant).
    private void SubsManager_OnEventRemoved(object sender, string eventName)
    {
        if (!_persistentConnection.IsConnected)
        {
            _persistentConnection.TryConnect();
        }

        using var channel = _persistentConnection.CreateChannel();
        channel.QueueUnbind(ResolveEndpointName(eventName), eventName, eventName);
        if (_consumerChannels.TryGetValue(eventName, out var consumerChannel))
        {
            consumerChannel.Close();
            consumerChannel.Dispose();
            _consumerChannels.Remove(eventName);
        }

        _endpointNames.Remove(eventName);
    }

    public async Task PublishAsync(IntegrationEvent ev)
    {
        if (!_persistentConnection.IsConnected)
        {
            _persistentConnection.TryConnect();
        }

        var eventName = ev.GetType().Name;

        var policy = Policy.Handle<BrokerUnreachableException>()
            .Or<SocketException>()
            .WaitAndRetryAsync(
                _retryCount,
                retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                (ex, time) =>
                {
                    _logger.IntegrationLogWarning(
                        ev,
                        ex,
                        "Could not publish event {IntegrationEventType} after {TotalSeconds}s with message: {ExceptionMessage}",
                        ev.GetType().Name,
                        time.TotalSeconds,
                        ex.Message);
                });

        _logger.IntegrationLogDebug(ev, $"Creating channel to publish event {ev.GetType().Name}");

        var body = JsonSerializer.SerializeToUtf8Bytes(
            ev,
            ev.GetType(),
            new JsonSerializerOptions
            {
                WriteIndented = true
            });
        await policy.ExecuteAsync(() =>
            {
                using var channel = _persistentConnection.CreateChannel();
                // Confirm + BasicReturn on the publish channel — consumer-channel handlers never see returns.
                var unroutable = 0;
                channel.BasicReturn += (_, ea) =>
                {
                    Interlocked.Exchange(ref unroutable, 1);
                    _logger.IntegrationLogWarning(
                        ev,
                        "Unroutable message while publishing event {IntegrationEventType}: reply-code={ReplyCode} reply-text={ReplyText}",
                        eventName,
                        ea.ReplyCode,
                        ea.ReplyText);
                };
                channel.ConfirmSelect();

                _logger.IntegrationLogDebug(ev, $"Declaring exchange to publish event {ev.GetType().Name}");
                channel.ExchangeDeclare(eventName, "topic");

                var properties = channel.CreateBasicProperties();
                properties.DeliveryMode = 2; // persistent
                _logger.IntegrationLogInformation(ev, $"Publishing event {ev.GetType().Name}");
                channel.BasicPublish(eventName, eventName, true, properties, body);
                // Wait so Basic.Return (mandatory) is delivered before we dispose the channel.
                channel.WaitForConfirmsOrDie(TimeSpan.FromSeconds(30));
                if (Interlocked.CompareExchange(ref unroutable, 0, 0) == 1)
                {
                    throw new InvalidOperationException($"Unroutable message while publishing event {eventName}");
                }

                return Task.CompletedTask;
            })
            .ConfigureAwait(false);
    }

    public Task SubscribeDynamicAsync<TIntegrationEventHandler>(string eventName)
        where TIntegrationEventHandler : IDynamicIntegrationEventHandler
    {
        var eventHandlerName = typeof(TIntegrationEventHandler).GetGenericTypeName();
        _logger.IntegrationLog(eventName, _serviceName, LogLevel.Debug, "Subscribing to dynamic event {IntegrationEventType} with {IntegrationEventHandler}", eventName, eventHandlerName);
        _consumerSync.Wait();
        try
        {
            // Same as typed/batch and ASB: first handler for this event name creates topology and starts consume.
            var isFirstHandlerForEvent = !_subsManager.HasSubscriptionsForEvent(eventName);
            if (isFirstHandlerForEvent)
            {
                EnsureConsumerChannel(eventName);
            }

            _subsManager.AddDynamicSubscription<TIntegrationEventHandler>(eventName);
            if (isFirstHandlerForEvent)
            {
                StartBasicConsume(eventName);
            }
        }
        finally
        {
            _consumerSync.Release();
        }

        return Task.CompletedTask;
    }

    public Task SubscribeAsync<TIntegrationEvent, TIntegrationEventHandler>(string? endpointName = null)
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventHandler<TIntegrationEvent>
    {
        var eventName = _subsManager.GetEventKey<TIntegrationEvent>();
        var eventHandlerName = typeof(TIntegrationEventHandler).GetGenericTypeName();
        _logger.IntegrationLog(eventName, _serviceName, LogLevel.Debug, "Subscribing to event {IntegrationEventType} with {IntegrationEventHandler}", eventName, eventHandlerName);
        _consumerSync.Wait();
        try
        {
            RememberEndpointName(eventName, endpointName);
            var isFirstHandlerForEvent = !_subsManager.HasSubscriptionsForEvent(eventName);
            if (isFirstHandlerForEvent)
            {
                EnsureConsumerChannel(eventName);
            }

            _subsManager.AddSubscription<TIntegrationEvent, TIntegrationEventHandler>();
            if (isFirstHandlerForEvent)
            {
                StartBasicConsume(eventName);
            }
        }
        finally
        {
            _consumerSync.Release();
        }

        return Task.CompletedTask;
    }

    public Task SubscribeBatchAsync<TIntegrationEvent, TIntegrationEventHandler>(
        IntegrationEventBatchOptions options,
        string? endpointName = null)
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventBatchHandler<TIntegrationEvent>
    {
        var eventName = _subsManager.GetEventKey<TIntegrationEvent>();
        var eventHandlerName = typeof(TIntegrationEventHandler).GetGenericTypeName();
        _logger.IntegrationLog(
            eventName,
            _serviceName,
            LogLevel.Debug,
            "Subscribing batch handler {IntegrationEventHandler} to event {IntegrationEventType}",
            eventHandlerName,
            eventName);
        _consumerSync.Wait();
        try
        {
            RememberEndpointName(eventName, endpointName);
            var isFirstHandlerForEvent = !_subsManager.HasSubscriptionsForEvent(eventName);
            if (isFirstHandlerForEvent)
            {
                EnsureConsumerChannel(eventName);
            }

            _subsManager.AddBatchSubscription<TIntegrationEvent, TIntegrationEventHandler>(options);
            if (isFirstHandlerForEvent)
            {
                StartBasicConsume(eventName);
            }
        }
        finally
        {
            _consumerSync.Release();
        }

        return Task.CompletedTask;
    }

    private string ResolveEndpointName(string eventName)
    {
        if (_endpointNames.TryGetValue(eventName, out var endpointName) && !string.IsNullOrWhiteSpace(endpointName))
        {
            return endpointName;
        }

        return _endpointNameFormatter.Format(eventName, _serviceName);
    }

    // Caller holds _consumerSync. Override applies only before topology exists (first handler wins).
    private void RememberEndpointName(string eventName, string? endpointName)
    {
        if (string.IsNullOrWhiteSpace(endpointName) || _consumerChannels.ContainsKey(eventName))
        {
            return;
        }

        _endpointNames[eventName] = endpointName!;
    }

    // Caller holds _consumerSync.
    private void EnsureConsumerChannel(string eventName)
    {
        if (_consumerChannels.ContainsKey(eventName))
        {
            return;
        }

        if (!_persistentConnection.IsConnected)
        {
            _persistentConnection.TryConnect();
        }

        _consumerChannels[eventName] = CreateConsumerChannel(eventName);
        _consumerChannels[eventName].QueueBind(ResolveEndpointName(eventName), eventName, eventName);
    }

    public Task UnsubscribeAsync<TIntegrationEvent, TIntegrationEventHandler>()
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventHandler<TIntegrationEvent>
    {
        var eventName = _subsManager.GetEventKey<TIntegrationEvent>();
        var eventHandlerName = typeof(TIntegrationEventHandler).GetGenericTypeName();
        _logger.IntegrationLog(eventName, _serviceName, LogLevel.Debug, "Unsubscribing from event {IntegrationEventType} with {IntegrationEventHandler}", eventName, eventHandlerName);
        _consumerSync.Wait();
        try
        {
            _subsManager.RemoveSubscription<TIntegrationEvent, TIntegrationEventHandler>();
        }
        finally
        {
            _consumerSync.Release();
        }

        return Task.CompletedTask;
    }

    public Task UnsubscribeBatchAsync<TIntegrationEvent, TIntegrationEventHandler>()
        where TIntegrationEvent : IntegrationEvent
        where TIntegrationEventHandler : IIntegrationEventBatchHandler<TIntegrationEvent>
    {
        var eventName = _subsManager.GetEventKey<TIntegrationEvent>();
        var eventHandlerName = typeof(TIntegrationEventHandler).GetGenericTypeName();
        _logger.IntegrationLog(
            eventName,
            _serviceName,
            LogLevel.Debug,
            "Unsubscribing batch handler {IntegrationEventHandler} from event {IntegrationEventType}",
            eventHandlerName,
            eventName);
        _consumerSync.Wait();
        try
        {
            _subsManager.RemoveBatchSubscription<TIntegrationEvent, TIntegrationEventHandler>();
        }
        finally
        {
            _consumerSync.Release();
        }

        return Task.CompletedTask;
    }

    public Task UnsubscribeDynamicAsync<TIntegrationEventHandler>(string eventName)
        where TIntegrationEventHandler : IDynamicIntegrationEventHandler
    {
        var eventHandlerName = typeof(TIntegrationEventHandler).GetGenericTypeName();
        _logger.IntegrationLog(eventName, _serviceName, LogLevel.Debug, "Unsubscribing from dynamic event {IntegrationEventType} with {IntegrationEventHandler}", eventName, eventHandlerName);
        _consumerSync.Wait();
        try
        {
            _subsManager.RemoveDynamicSubscription<TIntegrationEventHandler>(eventName);
        }
        finally
        {
            _consumerSync.Release();
        }

        return Task.CompletedTask;
    }

    public void Dispose()
    {
        _consumerSync.Wait();
        try
        {
            foreach (var eventQueueToChannel in _consumerChannels)
            {
                eventQueueToChannel.Value.Dispose();
            }

            _consumerChannels.Clear();
            _endpointNames.Clear();
            _subsManager.Clear();
        }
        finally
        {
            _consumerSync.Release();
        }
    }

    // Caller holds _consumerSync (or recreates under that semaphore from CallbackException).
    private void StartBasicConsume(string eventName)
    {
        _logger.IntegrationLog(eventName, _serviceName, LogLevel.Debug, "Starting basic consume for event {IntegrationEventType}", eventName);
        if (_consumerChannels.TryGetValue(eventName, out var consumerChannel))
        {
            var consumer = new AsyncEventingBasicConsumer(consumerChannel);
            consumer.Received += Consumer_Received;
            consumerChannel.BasicConsume(ResolveEndpointName(eventName), false, consumer);
        }
        else
        {
            _logger.IntegrationLog(eventName, _serviceName, LogLevel.Error, $"StartBasicConsume event {eventName} can't call on _consumerChannel == null");
        }
    }

    private async Task Consumer_Received(object sender, BasicDeliverEventArgs eventArgs)
    {
        var eventName = eventArgs.RoutingKey;
        var message = Encoding.UTF8.GetString(eventArgs.Body.ToArray());
        var basicConsumer = (AsyncEventingBasicConsumer)sender;
        try
        {
            // ProcessEventAsync awaits batch EnqueueAsync until flush+Handle completes — ack only after that succeeds.
            await ProcessEventAsync(eventName, message).ConfigureAwait(false);
            basicConsumer.Model.BasicAck(eventArgs.DeliveryTag, false);
        }
        catch (Exception ex)
        {
            _logger.IntegrationLog(eventName, _serviceName, LogLevel.Warning, ex, $"Error processing event {eventName} message: {ex.Message}");
            // Requeue so the broker can redeliver; replace with DLX when dead-letter topology is ready.
            // https://www.rabbitmq.com/dlx.html
            basicConsumer.Model.BasicNack(eventArgs.DeliveryTag, false, requeue: true);
        }

        await Task.Yield();
    }

    private IModel CreateConsumerChannel(string eventName)
    {
        if (!_persistentConnection.IsConnected)
        {
            _persistentConnection.TryConnect();
        }

        _logger.IntegrationLog(eventName, _serviceName, LogLevel.Debug, $"Creating consumer channel for event {eventName}");
        var channel = _persistentConnection.CreateChannel();
        channel.ExchangeDeclare(eventName, "topic");
        channel.QueueDeclare(ResolveEndpointName(eventName), true, false, false, null);
        channel.CallbackException += (_, ea) =>
        {
            _consumerSync.Wait();
            try
            {
                _logger.IntegrationLog(eventName, _serviceName, LogLevel.Warning, ea.Exception, $"Recreating consumer channel for event {eventName}");
                if (_consumerChannels.TryGetValue(eventName, out var existing))
                {
                    existing.Dispose();
                }

                _consumerChannels[eventName] = CreateConsumerChannel(eventName);
                _consumerChannels[eventName].QueueBind(ResolveEndpointName(eventName), eventName, eventName);
                StartBasicConsume(eventName);
            }
            finally
            {
                _consumerSync.Release();
            }
        };

        return channel;
    }

    private async Task ProcessEventAsync(string eventName, string message)
    {
        _logger.IntegrationLog(eventName, _serviceName, LogLevel.Debug, $"Processing event {eventName}");
        if (!_subsManager.HasSubscriptionsForEvent(eventName))
        {
            _logger.IntegrationLog(eventName, _serviceName, LogLevel.Warning, $"No subscription for event {eventName}");
            return;
        }

        var scope = _serviceScopeFactory.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            using var _ = new ScopeServiceProviderAccessorContext(scope.ServiceProvider);
            await InvokeHandlersAsync(scope.ServiceProvider, eventName, message).ConfigureAwait(false);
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
            // Propagate final failure so Consumer_Received does not ack (batch flush waits inside EnqueueAsync).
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
                            await Task.Yield();
                            await handler.Handle(eventData).ConfigureAwait(false);
                            return;
                        }

                        var eventType = _subsManager.GetEventTypeByName(eventName);
                        var integrationEvent = JsonSerializer.Deserialize(
                            message,
                            eventType,
                            new JsonSerializerOptions
                            {
                                PropertyNameCaseInsensitive = true
                            });

                        if (integrationEvent is not IntegrationEvent ev)
                        {
                            return;
                        }

                        ProcessEventHandlerBehaviours(serviceProvider, ev);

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
                        await Task.Yield();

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
        // TODO: remove try catch after release
        try
        {
            var handlerBehaviors = serviceProvider.GetServices<IIntegrationEventHandlerBehavior>();

            foreach (var handlerBehavior in handlerBehaviors)
            {
                handlerBehavior.Handle(integrationEvent);
            }
        }
        catch (Exception ex)
        {
            _logger.IntegrationLogError(integrationEvent, ex, $"Error occurred while executing handler behavior for event {integrationEvent.GetType().Name}");
        }
    }
}
