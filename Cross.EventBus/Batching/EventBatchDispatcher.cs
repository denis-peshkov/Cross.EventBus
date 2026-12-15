namespace Cross.EventBus.Batching;

/// <summary>
/// In-process batch accumulator keyed by handler type, event type, and optional group key.
/// </summary>
public sealed class EventBatchDispatcher : IEventBatchDispatcher, IAsyncDisposable
{
    private readonly ConcurrentDictionary<string, BatchBucket> _buckets = new ConcurrentDictionary<string, BatchBucket>();

    private volatile bool _disposed;

    public Task EnqueueAsync(
        IntegrationEvent integrationEvent,
        SubscriptionInfo subscription,
        Type eventType,
        IServiceScopeFactory scopeFactory,
        CancellationToken cancellationToken = default)
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(EventBatchDispatcher));
        }

        if (integrationEvent == null)
        {
            throw new ArgumentNullException(nameof(integrationEvent));
        }

        if (subscription == null)
        {
            throw new ArgumentNullException(nameof(subscription));
        }

        if (!subscription.IsBatch || subscription.BatchOptions == null)
        {
            throw new ArgumentException("Subscription is not a batch subscription.", nameof(subscription));
        }

        if (eventType == null)
        {
            throw new ArgumentNullException(nameof(eventType));
        }

        if (scopeFactory == null)
        {
            throw new ArgumentNullException(nameof(scopeFactory));
        }

        var groupKey = subscription.BatchOptions.GroupBy?.Invoke(integrationEvent) ?? string.Empty;
        var bucketKey = $"{subscription.HandlerType.FullName}|{eventType.FullName}|{groupKey}";
        var bucket = _buckets.GetOrAdd(
            bucketKey,
            _ => new BatchBucket(subscription.HandlerType, eventType, subscription.BatchOptions, scopeFactory));

        return bucket.EnqueueAsync(integrationEvent, cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        foreach (var bucket in _buckets.Values)
        {
            await bucket.DisposeAsync().ConfigureAwait(false);
        }

        _buckets.Clear();
    }

    private sealed class BatchBucket : IAsyncDisposable
    {
        private readonly Type _handlerType;

        private readonly Type _eventType;

        private readonly IntegrationEventBatchOptions _options;

        private readonly IServiceScopeFactory _scopeFactory;

        private readonly SemaphoreSlim _concurrency;

        private readonly object _gate = new object();

        private readonly List<PendingItem> _pending = new List<PendingItem>();

        private readonly HashSet<Task> _inflightFlushes = new HashSet<Task>();

        private Timer? _timer;

        private bool _disposed;

        public BatchBucket(
            Type handlerType,
            Type eventType,
            IntegrationEventBatchOptions options,
            IServiceScopeFactory scopeFactory)
        {
            _handlerType = handlerType;
            _eventType = eventType;
            _options = options;
            _scopeFactory = scopeFactory;
            _concurrency = new SemaphoreSlim(options.ConcurrencyLimit, options.ConcurrencyLimit);
        }

        public Task EnqueueAsync(IntegrationEvent integrationEvent, CancellationToken cancellationToken)
        {
            var pending = new PendingItem(integrationEvent);
            lock (_gate)
            {
                ThrowIfDisposed();
                _pending.Add(pending);
                if (_pending.Count >= _options.MessageLimit)
                {
                    StopTimer_NoLock();
                    var toFlush = TakePending_NoLock();
                    StartFlush_NoLock(toFlush);
                }
                else
                {
                    EnsureTimer_NoLock();
                }
            }

            cancellationToken.Register(
                static state => ((PendingItem)state!).TryCancel(),
                pending);

            return pending.Completion.Task;
        }

        private void EnsureTimer_NoLock()
        {
            if (_timer != null)
            {
                return;
            }

            _timer = new Timer(
                static state => ((BatchBucket)state!).OnTimer(),
                this,
                _options.TimeLimit,
                Timeout.InfiniteTimeSpan);
        }

        private void StopTimer_NoLock()
        {
            _timer?.Dispose();
            _timer = null;
        }

        private void OnTimer()
        {
            List<PendingItem> toFlush;
            lock (_gate)
            {
                if (_disposed || _pending.Count == 0)
                {
                    StopTimer_NoLock();
                    return;
                }

                StopTimer_NoLock();
                toFlush = TakePending_NoLock();
                StartFlush_NoLock(toFlush);
            }
        }

        private List<PendingItem> TakePending_NoLock()
        {
            var snapshot = new List<PendingItem>(_pending);
            _pending.Clear();
            return snapshot;
        }

        /// <summary>
        /// Starts a flush and tracks it so dispose can await in-flight work (not only leftover _pending).
        /// Caller must hold <see cref="_gate"/>.
        /// </summary>
        private void StartFlush_NoLock(List<PendingItem> items)
        {
            if (items.Count == 0)
            {
                return;
            }

            var flushTask = FlushAsync(items);
            _inflightFlushes.Add(flushTask);
            _ = flushTask.ContinueWith(
                static (completed, state) =>
                {
                    var bucket = (BatchBucket)state!;
                    lock (bucket._gate)
                    {
                        bucket._inflightFlushes.Remove(completed);
                    }
                },
                this,
                CancellationToken.None,
                TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);
        }

        private async Task FlushAsync(List<PendingItem> items)
        {
            if (items.Count == 0)
            {
                return;
            }

            await _concurrency.WaitAsync().ConfigureAwait(false);
            try
            {
                var scope = _scopeFactory.CreateAsyncScope();
                await using (scope.ConfigureAwait(false))
                {
                    var handler = scope.ServiceProvider.GetService(_handlerType);
                    if (handler == null)
                    {
                        var missing = new InvalidOperationException($"Batch handler {_handlerType.Name} is not registered in DI.");
                        foreach (var item in items)
                        {
                            item.TrySetException(missing);
                        }

                        return;
                    }

                    var list = CreateTypedList(items);
                    var handleMethod = typeof(IIntegrationEventBatchHandler<>)
                        .MakeGenericType(_eventType)
                        .GetMethod(nameof(IIntegrationEventBatchHandler<IntegrationEvent>.Handle));
                    if (handleMethod == null)
                    {
                        var missing = new MissingMethodException(_handlerType.FullName, "Handle");
                        foreach (var item in items)
                        {
                            item.TrySetException(missing);
                        }

                        return;
                    }

                    var task = (Task)handleMethod.Invoke(handler, new object[] { list })!;
                    await task.ConfigureAwait(false);
                }

                foreach (var item in items)
                {
                    item.TrySetResult();
                }
            }
            catch (Exception ex)
            {
                foreach (var item in items)
                {
                    item.TrySetException(ex);
                }
            }
            finally
            {
                _concurrency.Release();
            }
        }

        private object CreateTypedList(List<PendingItem> items)
        {
            var listType = typeof(List<>).MakeGenericType(_eventType);
            var list = (System.Collections.IList)Activator.CreateInstance(listType)!;
            foreach (var item in items)
            {
                list.Add(item.Event);
            }

            return list;
        }

        public async ValueTask DisposeAsync()
        {
            List<PendingItem> remaining;
            lock (_gate)
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
                StopTimer_NoLock();
                remaining = TakePending_NoLock();
                if (remaining.Count > 0)
                {
                    StartFlush_NoLock(remaining);
                }
            }

            Task[] inflight;
            lock (_gate)
            {
                inflight = _inflightFlushes.ToArray();
            }

            try
            {
                if (inflight.Length > 0)
                {
                    await Task.WhenAll(inflight).ConfigureAwait(false);
                }
            }
            finally
            {
                _concurrency.Dispose();
            }
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(BatchBucket));
            }
        }

        private sealed class PendingItem
        {
            public PendingItem(IntegrationEvent integrationEvent)
            {
                Event = integrationEvent;
                Completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            }

            public IntegrationEvent Event { get; }

            public TaskCompletionSource Completion { get; }

            public void TrySetResult() => Completion.TrySetResult();

            public void TrySetException(Exception exception) => Completion.TrySetException(exception);

            public void TryCancel() => Completion.TrySetCanceled();
        }
    }
}
