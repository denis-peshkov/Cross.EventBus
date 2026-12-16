namespace Cross.EventBus.IntegrationEventLog.Extensions;

public static class EventBusBuilderExtensions
{
    /// <summary>
    /// Registers facade + integration event log outbox.
    /// </summary>
    public static IEventBusBuilder UseOutbox<TDatabaseContext>(this IEventBusBuilder builder)
        where TDatabaseContext : DbContext
    {
        if (builder == null)
        {
            throw new ArgumentNullException(nameof(builder));
        }

#pragma warning disable CS0618
        builder.Services.AddEventBusWithIntegrationEventLogModule<TDatabaseContext>();
#pragma warning restore CS0618
        return builder;
    }
}
