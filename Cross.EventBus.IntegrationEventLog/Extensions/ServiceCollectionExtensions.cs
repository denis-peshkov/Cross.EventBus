namespace Cross.EventBus.IntegrationEventLog.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers facade + integration event log.
    /// Prefer <c>services.AddCrossEventBus(bus =&gt; bus.UseOutbox&lt;TDatabaseContext&gt;())</c>.
    /// </summary>
    [Obsolete("Use services.AddCrossEventBus(bus => bus.UseOutbox<TDatabaseContext>()).")]
    public static IServiceCollection AddEventBusWithIntegrationEventLogModule<TDatabaseContext>(this IServiceCollection services)
        where TDatabaseContext : DbContext
    {
#pragma warning disable CS0618
        services.AddQueueModule();
#pragma warning restore CS0618
        services.AddIntegrationEventLog<TDatabaseContext>();

        return services;
    }

    private static IServiceCollection AddIntegrationEventLog<TDatabaseContext>(this IServiceCollection services)
        where TDatabaseContext : DbContext
    {
        services.TryAddTransient<Func<DbConnection, IIntegrationEventLogService>>(_ => c => new IntegrationEventLogService(c));
        services.TryAddTransient<IEventBusWithIntegrationEventLogService, EventBusWithIntegrationEventLogService<TDatabaseContext>>();

        return services;
    }
}
