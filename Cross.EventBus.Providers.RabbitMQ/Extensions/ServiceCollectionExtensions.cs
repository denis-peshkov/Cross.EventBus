namespace Cross.EventBus.Providers.RabbitMQ.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Prefer <c>services.AddCrossEventBus(bus =&gt; bus.UseRabbitMq())</c>.
    /// </summary>
    [Obsolete("Use services.AddCrossEventBus(bus => bus.UseRabbitMq()).")]
    public static IServiceCollection AddRabbitMqModule(this IServiceCollection services, IConfiguration configuration, IHealthChecksBuilder hcBuilder, string nameHealthCheck)
    {
        return AddRabbitMqModuleCore(services, configuration, hcBuilder, nameHealthCheck);
    }

    internal static IServiceCollection AddRabbitMqModuleCore(
        this IServiceCollection services,
        IConfiguration configuration,
        IHealthChecksBuilder? hcBuilder,
        string nameHealthCheck)
    {
        services.AddEventBus(configuration);
        services.AddRabbitMq(configuration);
        hcBuilder?.AddCustomHealthCheck(configuration, nameHealthCheck);

        return services;
    }

    private static void AddEventBus(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton<IScopeServiceProviderAccessor, ScopeServiceProviderAccessor>();
        services.TryAddSingleton<IEndpointNameFormatter, DefaultEndpointNameFormatter>();

        services.TryAddSingleton<IEventBusTransport>(sp =>
        {
            var rabbitMqPersistentConnection = sp.GetRequiredService<IRabbitMqPersistentConnection>();
            var iServiceScopeFactory = sp.GetRequiredService<IServiceScopeFactory>();
            var logger = sp.GetRequiredService<ILogger<RabbitMqEventBus>>();
            var eventBusSubscriptionsManager = sp.GetRequiredService<IEventBusSubscriptionsManager>();
            var eventBusRetryCountValue = configuration[EventBusConst.EVENT_BUS_RETRY_COUNT];
            var retryCount = !string.IsNullOrEmpty(eventBusRetryCountValue)
                ? int.Parse(eventBusRetryCountValue)
                : 5;
            var subscriptionName = configuration[EventBusConst.SUBSCRIPTION_CLIENT_NAME];
            var endpointNameFormatter = sp.GetRequiredService<IEndpointNameFormatter>();
            var batchDispatcher = sp.GetService<IEventBatchDispatcher>() ?? new EventBatchDispatcher();

            return new RabbitMqEventBus(
                rabbitMqPersistentConnection,
                logger,
                iServiceScopeFactory,
                eventBusSubscriptionsManager,
                subscriptionName,
                retryCount,
                endpointNameFormatter,
                batchDispatcher);
        });

        services.TryAddSingleton<IEventBatchDispatcher, EventBatchDispatcher>();
        services.TryAddSingleton<IEventBusSubscriptionsManager, InMemoryEventBusSubscriptionsManager>();
    }

    private static void AddRabbitMq(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton<IRabbitMqPersistentConnection>(sp =>
        {
            var logger = sp.GetRequiredService<ILogger<DefaultRabbitMqPersistentConnection>>();
            var factory = new ConnectionFactory
            {
                HostName = configuration[EventBusConst.EVENT_BUS_CONNECTION],
                DispatchConsumersAsync = true,
                AutomaticRecoveryEnabled = true,
                NetworkRecoveryInterval = TimeSpan.FromSeconds(5),
                TopologyRecoveryEnabled = true,
            };
            var eventBusUserNameValue = configuration[EventBusConst.EVENT_BUS_USER_NAME];
            if (!string.IsNullOrEmpty(eventBusUserNameValue))
            {
                factory.UserName = eventBusUserNameValue;
            }

            var eventBusPasswordValue = configuration[EventBusConst.EVENT_BUS_PASSWORD];
            if (!string.IsNullOrEmpty(eventBusPasswordValue))
            {
                factory.Password = eventBusPasswordValue;
            }

            var retryCount = 1;
            var eventBusRetryCountValue = configuration[EventBusConst.EVENT_BUS_RETRY_COUNT];
            if (!string.IsNullOrEmpty(eventBusRetryCountValue))
            {
                retryCount = int.Parse(eventBusRetryCountValue);
            }

            return new DefaultRabbitMqPersistentConnection(factory, logger, retryCount);
        });
    }

    private static void AddCustomHealthCheck(this IHealthChecksBuilder hcBuilder, IConfiguration configuration, string name)
    {
        hcBuilder.AddRabbitMQ(
            rabbitConnectionString: BuildHealthCheckConnectionString(configuration),
            name: name + "-rabbitmqbus-check",
            tags: new[]
            {
                "rabbitmqbus"
            });
    }

    // Same host/user/password as ConnectionFactory — health must not probe as guest while the app uses app credentials.
    internal static string BuildHealthCheckConnectionString(IConfiguration configuration)
    {
        var host = configuration[EventBusConst.EVENT_BUS_CONNECTION] ?? string.Empty;
        var userName = configuration[EventBusConst.EVENT_BUS_USER_NAME];
        if (string.IsNullOrEmpty(userName))
        {
            return $"amqp://{host}";
        }

        var user = Uri.EscapeDataString(userName);
        var password = configuration[EventBusConst.EVENT_BUS_PASSWORD];
        if (string.IsNullOrEmpty(password))
        {
            return $"amqp://{user}@{host}";
        }

        return $"amqp://{user}:{Uri.EscapeDataString(password)}@{host}";
    }
}
