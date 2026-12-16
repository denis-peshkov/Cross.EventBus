namespace Cross.EventBus.Contract.Integrations;

public class SubscriptionInfo
{
    public bool IsDynamic { get; }

    public bool IsBatch { get; }

    public Type HandlerType { get; }

    public IntegrationEventBatchOptions? BatchOptions { get; }

    private SubscriptionInfo(bool isDynamic, bool isBatch, Type handlerType, IntegrationEventBatchOptions? batchOptions)
    {
        IsDynamic = isDynamic;
        IsBatch = isBatch;
        HandlerType = handlerType;
        BatchOptions = batchOptions;
    }

    public static SubscriptionInfo Dynamic(Type handlerType) => new(true, false, handlerType, null);

    public static SubscriptionInfo Typed(Type handlerType) => new(false, false, handlerType, null);

    public static SubscriptionInfo Batch(Type handlerType, IntegrationEventBatchOptions options)
    {
        if (options == null)
        {
            throw new ArgumentNullException(nameof(options));
        }

        options.Validate();
        return new SubscriptionInfo(false, true, handlerType, options);
    }
}
