namespace Cross.EventBus.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers EventBus facade and handlers. Expects <see cref="IConfiguration"/> already on <paramref name="services"/>.
    /// Inside <paramref name="configure"/> call a transport (<c>UseRabbitMq</c> / <c>UseAzureServiceBus</c>) and <c>AddHandler</c>.
    /// </summary>
    public static IServiceCollection AddCrossEventBus(
        this IServiceCollection services,
        Action<IEventBusBuilder> configure)
    {
        if (services == null)
        {
            throw new ArgumentNullException(nameof(services));
        }

        return services.AddCrossEventBus(GetRequiredConfiguration(services), configure);
    }

    /// <summary>
    /// Same as <see cref="AddCrossEventBus(IServiceCollection, Action{IEventBusBuilder})"/> with explicit configuration.
    /// </summary>
    public static IServiceCollection AddCrossEventBus(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<IEventBusBuilder> configure)
    {
        if (services == null)
        {
            throw new ArgumentNullException(nameof(services));
        }

        if (configuration == null)
        {
            throw new ArgumentNullException(nameof(configuration));
        }

        if (configure == null)
        {
            throw new ArgumentNullException(nameof(configure));
        }

        services.TryAddSingleton<IEndpointNameFormatter, DefaultEndpointNameFormatter>();
        services.TryAddSingleton<IEventBatchDispatcher, EventBatchDispatcher>();

        var builder = new EventBusBuilder(services, configuration);
        configure(builder);

        RegisterFacade(services);
        services.AddSingleton(new EventBusHandlerRegistrationCollection(builder.Registrations));
        services.AddHostedService<EventBusSubscriptionHostedService>();

        return services;
    }

    /// <summary>
    /// Obsolete: facade is always registered by <see cref="AddCrossEventBus"/>. Kept as no-op for migration.
    /// </summary>
    [Obsolete("Facade is registered automatically by AddCrossEventBus; AddQueue is a no-op.")]
    public static IEventBusBuilder AddQueue(this IEventBusBuilder builder)
    {
        if (builder == null)
        {
            throw new ArgumentNullException(nameof(builder));
        }

        return builder;
    }

    /// <summary>
    /// Obsolete: use <see cref="AddCrossEventBus"/>.
    /// </summary>
    [Obsolete("Use services.AddCrossEventBus(bus => bus.UseRabbitMq() /* or UseAzureServiceBus */).")]
    public static IServiceCollection AddQueueModule(this IServiceCollection services)
    {
        if (services == null)
        {
            throw new ArgumentNullException(nameof(services));
        }

        RegisterFacade(services);
        return services;
    }

    private static void RegisterFacade(IServiceCollection services)
    {
        services.TryAddSingleton<IScopeServiceProviderAccessor, ScopeServiceProviderAccessor>();
        services.TryAddTransient<IIntegrationEventEnricher, HeadersContextEventEnricher>();
        services.TryAddTransient<IIntegrationEventHandlerBehavior, HeadersContextEventHandlerBehavior>();
        services.TryAddSingleton<IEventBus, EventBusService>();
    }

    private static IConfiguration GetRequiredConfiguration(IServiceCollection services)
    {
        foreach (var descriptor in services)
        {
            if (descriptor.ServiceType != typeof(IConfiguration))
            {
                continue;
            }

            if (descriptor.ImplementationInstance is IConfiguration configuration)
            {
                return configuration;
            }
        }

        throw new InvalidOperationException(
            "IConfiguration is not registered on IServiceCollection as an instance. " +
            "Call AddCrossEventBus after the host registered configuration, " +
            "or use AddCrossEventBus(configuration, configure).");
    }
}
