namespace Cross.EventBus.Providers.AzureServiceBus.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Prefer <c>services.AddCrossEventBus(bus =&gt; bus.UseAzureServiceBus())</c>.
    /// </summary>
    [Obsolete("Use services.AddCrossEventBus(bus => bus.UseAzureServiceBus()).")]
    public static IServiceCollection AddAzureServiceBusModule(this IServiceCollection services, IConfiguration configuration, IHealthChecksBuilder hcBuilder, string nameHealthCheck)
        => AddAzureServiceBusModuleCore(services, configuration, hcBuilder, nameHealthCheck);

    internal static IServiceCollection AddAzureServiceBusModuleCore(
        this IServiceCollection services,
        IConfiguration configuration,
        IHealthChecksBuilder? hcBuilder,
        string nameHealthCheck)
    {
        services.AddAzureServiceBus(configuration);
        services.AddEventBus(configuration);
        hcBuilder?.AddCustomHealthCheck(configuration, nameHealthCheck);
        return services;
    }

    private static void AddEventBus(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton<IScopeServiceProviderAccessor, ScopeServiceProviderAccessor>();
        services.TryAddSingleton<IEndpointNameFormatter, DefaultEndpointNameFormatter>();

        services.TryAddSingleton<IEventBusTransport>(sp =>
        {
            var broker = sp.GetRequiredService<IAzureServiceBusBroker>();
            var iServiceScopeFactory = sp.GetRequiredService<IServiceScopeFactory>();
            var logger = sp.GetRequiredService<ILogger<AzureServiceBusEventBus>>();
            var eventBusSubscriptionsManager = sp.GetRequiredService<IEventBusSubscriptionsManager>();
            var subscriptionName = configuration[EventBusConst.SUBSCRIPTION_CLIENT_NAME];
            var endpointNameFormatter = sp.GetRequiredService<IEndpointNameFormatter>();
            var batchDispatcher = sp.GetService<IEventBatchDispatcher>() ?? new EventBatchDispatcher();

            return new AzureServiceBusEventBus(
                broker,
                logger,
                eventBusSubscriptionsManager,
                iServiceScopeFactory,
                subscriptionName,
                endpointNameFormatter,
                batchDispatcher);
        });

        services.TryAddSingleton<IEventBatchDispatcher, EventBatchDispatcher>();
        services.TryAddSingleton<IEventBusSubscriptionsManager, InMemoryEventBusSubscriptionsManager>();
    }

    private static void AddAzureServiceBus(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton<IAzureServiceBusPersistentConnection>(_ =>
        {
            var serviceBusConnectionString = configuration[EventBusConst.EVENT_BUS_CONNECTION];

            return new AzureServiceBusPersistentConnection(serviceBusConnectionString);
        });

        services.TryAddSingleton<IAzureServiceBusBroker, AzureServiceBusBroker>();
    }

    private static void AddCustomHealthCheck(this IHealthChecksBuilder hcBuilder, IConfiguration configuration, string name)
        => hcBuilder.AddAzureServiceBusTopic(
            connectionString: configuration[EventBusConst.EVENT_BUS_CONNECTION] ?? throw new InvalidOperationException("Не удалось получить строку подключения к брокеру сообщений."),
            topicName: "healthcheck",
            name: name + "-azureservicebus-check",
            tags: new[]
            {
                "azureservicebus"
            });
}
